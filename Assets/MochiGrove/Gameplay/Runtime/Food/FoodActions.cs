using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Gameplay.Runtime.Food
{
    /// <summary>Owns carcass yield, portion condition and Food's effect receipts on the session thread.</summary>
    public sealed class FoodActions : IFoodActions
    {
        private readonly Guid attempt;
        private readonly FoodDefinitions definitions;
        private readonly IActionParticipation participation;
        private readonly IFoodWorld world;
        private readonly Dictionary<Guid, FoodPortion> portions = new();
        private readonly Dictionary<SubjectRef, CarcassYield> carcasses = new();
        private readonly Dictionary<ActionEffectKey, CarcassYield> deaths = new();
        private readonly Dictionary<ActionEffectKey, SubjectRef> dispositions = new();
        private readonly Dictionary<string, CarcassYield> latestBody = new(StringComparer.Ordinal);
        private readonly Dictionary<ActionExecutionId, FoodAction> actions = new();
        private readonly List<FoodAction> active = new();
        private readonly List<FoodTrace> traces = new();
        private readonly List<FoodStageChanged> stages = new();
        private readonly List<FoodCommitted> commits = new();
        private bool writing, publishing, faulted;

        public long Tick { get; private set; }
        public long MissingThermalIntervals { get; private set; }
        public event Action<FoodCommitted> Committed;
        public event Action<FoodStageChanged> StageChanged;
        public event Action<FoodTrace> Trace;

        public FoodActions(Guid attempt, long tick, FoodDefinitions definitions, IActionParticipation participation,
            IFoodWorld world)
        {
            if (attempt == Guid.Empty || tick < 0) throw new ArgumentException("Invalid Food clock or attempt.");
            this.attempt = attempt;
            Tick = tick;
            this.definitions = definitions ?? throw new ArgumentNullException(nameof(definitions));
            this.participation = participation ?? throw new ArgumentNullException(nameof(participation));
            this.world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public FoodResult RegisterDeath(in HarvestSource source)
        {
            RequireIdle();
            if (!FoodIdentity.Valid(source.Body, SubjectKind.Body) || !FoodIdentity.Valid(source.DeathKey) ||
                string.IsNullOrWhiteSpace(source.HarvestDefinitionId))
                return FoodResult.Ineligible;
            if (deaths.TryGetValue(source.DeathKey, out var prior))
                return prior.Source.Body.Equals(source.Body) && prior.Source.Tick == source.Tick &&
                    prior.Source.HarvestDefinitionId == source.HarvestDefinitionId
                    ? FoodResult.AlreadyCommitted : FoodResult.Conflict;
            if (source.Tick != Tick) return FoodResult.Stale;
            if (latestBody.TryGetValue(source.Body.InstanceId, out var previous) &&
                (previous.Source.Body.Generation >= source.Body.Generation || !previous.Destroyed))
                return FoodResult.Conflict;
            if (!definitions.Harvests.TryGetValue(source.HarvestDefinitionId, out var definition))
                return FoodResult.Unknown;

            writing = true;
            try
            {
                var result = world.CheckDeath(source);
                if (result != FoodResult.Accepted) return result;
                var carcass = new CarcassYield(source, definition, ReadTemperature(source.Body));
                AddCarcass(carcass);
                if (carcass.Temperature.HasValue)
                    Emit(FoodTraceKind.CarcassScent, source.Body, null, Tick, definition.Scent, carcass.Freshness,
                        siteRevision: carcass.Temperature.Value.SiteRevision);
                Dispatch();
                return FoodResult.Accepted;
            }
            catch { faulted = true; throw; }
            finally { writing = false; }
        }

        // The body owner sends confirmed disposition before Food.Step for that tick.
        public FoodResult DestroyCarcass(in SubjectRef body, in ActionEffectKey key, long tick)
        {
            RequireIdle();
            if (dispositions.TryGetValue(key, out var prior))
                return prior.Equals(body) && carcasses[prior].Tick == tick
                    ? FoodResult.AlreadyCommitted : FoodResult.Conflict;
            if (!FoodIdentity.Valid(key)) return FoodResult.Ineligible;
            if (tick < Tick || tick - Tick > 1) return FoodResult.Stale;
            if (!carcasses.TryGetValue(body, out var carcass)) return FoodResult.Unknown;
            if (carcass.Destroyed) return FoodResult.Stale;

            writing = true;
            try
            {
                carcass.Destroy(key, tick);
                dispositions.Add(key, body);
                for (int i = active.Count - 1; i >= 0; i--)
                {
                    var action = active[i];
                    if (action.Request.Target.Equals(body)) Finish(i, action, FoodResult.Interrupted);
                }
                if (tick == Tick)
                {
                    Emit(FoodTraceKind.CarcassScent, body, null, tick, default, 0, remove: true);
                    Dispatch();
                }
                return FoodResult.Accepted;
            }
            catch { faulted = true; throw; }
            finally { writing = false; }
        }

        public FoodResult Start(in FoodRequest request)
        {
            RequireIdle();
            if (actions.TryGetValue(request.Execution, out var prior))
                return prior.Request.Matches(request)
                    ? prior.Receipt.HasValue ? FoodResult.AlreadyCommitted : prior.Result : FoodResult.Conflict;
            if (!ValidRequest(request)) return FoodResult.Ineligible;
            if (request.Tick != Tick) return FoodResult.Stale;
            if (request.Verb == FoodVerb.Butcher && request.ToolEntryId == Guid.Empty)
                return FoodResult.MissingTool;

            writing = true;
            try
            {
                CarcassYield carcass = null;
                CutRow row = null;
                FoodAccess access;
                FoodResult result;
                if (request.Target.Kind == SubjectKind.Body)
                {
                    if (!carcasses.TryGetValue(request.Target, out carcass)) return FoodResult.Unknown;
                    result = FindCut(request, carcass, out row, out access);
                }
                else result = world.CheckAccess(request, null, Tick, out access);
                if (result != FoodResult.Accepted) return result == FoodResult.Pending ? FoodResult.Stale : result;

                result = CheckCondition(request, row, carcass, access, out _, out _, out int duration);
                if (result != FoodResult.Accepted) return result;
                long deadline = checked(Tick + duration);
                // Offering reserves only the giver. The recipient continues their own action.
                if (!participation.TryAcquire(request.Execution, ActionKind.Physical, null)) return FoodResult.Busy;
                var action = new FoodAction(request, row, access, deadline);
                actions.Add(request.Execution, action);
                active.Add(action);
                if (request.Verb == FoodVerb.Butcher)
                    Emit(FoodTraceKind.CutSound, request.Target, action.Key, Tick, carcass.Definition.CutSound, 1);
                Dispatch();
                return request.Verb == FoodVerb.Offer ? FoodResult.Pending : FoodResult.Accepted;
            }
            catch { faulted = true; throw; }
            finally { writing = false; }
        }

        public void Cancel(in ActionExecutionId execution, long tick)
        {
            RequireIdle();
            if (tick < Tick || tick - Tick > 1 || !actions.TryGetValue(execution, out var action) ||
                action.Result != FoodResult.Pending) return;
            writing = true;
            try { Finish(active.IndexOf(action), action, FoodResult.Interrupted); }
            catch { faulted = true; throw; }
            finally { writing = false; }
        }

        public void Step(long tick)
        {
            RequireIdle();
            if (tick <= Tick || tick - Tick != 1)
                throw new ArgumentOutOfRangeException(nameof(tick), "Food requires one completed Environment interval per step.");

            writing = true;
            try
            {
                Tick = tick;
                foreach (var carcass in carcasses.Values) AdvanceCarcass(carcass);
                foreach (var portion in portions.Values) AdvancePortion(portion);

                if (active.Count > 1) active.Sort(FoodAction.Compare);
                for (int i = 0; i < active.Count;)
                {
                    var action = active[i];
                    var result = AdvanceAction(action);
                    if (result == FoodResult.Pending) i++;
                    else Finish(i, action, result);
                }
                Dispatch();
            }
            catch { faulted = true; throw; }
            finally { writing = false; }
        }

        public bool TryRead(Guid instanceId, long tick, out FoodRead read)
        {
            if (CanRead && tick == Tick && portions.TryGetValue(instanceId, out var portion))
            {
                read = portion.Read();
                return true;
            }
            read = default;
            return false;
        }

        public bool TryReceipt(in ActionEffectKey key, out FoodCommitted receipt)
        {
            if (CanRead && actions.TryGetValue(key.Execution, out var action) && action.Key.Equals(key) &&
                action.Receipt is FoodCommitted committed)
            {
                receipt = committed;
                return true;
            }
            receipt = default;
            return false;
        }

        public bool TryResult(in ActionExecutionId execution, out FoodResult result)
        {
            if (CanRead && actions.TryGetValue(execution, out var action))
            {
                result = action.Result;
                return true;
            }
            result = FoodResult.Unknown;
            return false;
        }

        public FoodSave Capture()
        {
            RequireIdle();
            var food = new List<FoodPortionSave>(portions.Count);
            foreach (var portion in portions.Values) food.Add(portion.Capture());
            food.Sort((a, b) => a.InstanceId.CompareTo(b.InstanceId));
            var bodies = new List<CarcassSave>(carcasses.Count);
            foreach (var carcass in carcasses.Values)
            {
                var saved = carcass.Capture();
                if (saved.Tick > Tick) throw new InvalidOperationException("Body disposition is awaiting its Food step.");
                bodies.Add(saved);
            }
            bodies.Sort((a, b) =>
            {
                int id = StringComparer.Ordinal.Compare(a.Source.Body.InstanceId, b.Source.Body.InstanceId);
                return id != 0 ? id : a.Source.Body.Generation.CompareTo(b.Source.Body.Generation);
            });
            var receipts = new List<FoodActionSave>(actions.Count);
            foreach (var action in actions.Values) receipts.Add(action.Capture());
            receipts.Sort((a, b) => FoodAction.Compare(a.Request.Execution, b.Request.Execution));
            return new FoodSave(FoodSave.CurrentVersion, attempt, Tick, food, bodies, receipts);
        }

        // Use a fresh attempt/session gate and already-prepared owner snapshots at the same tick.
        // Binding the imported ledger, thermal and actor state belongs to C00.
        public static FoodActions Restore(FoodSave save, FoodDefinitions definitions, IActionParticipation participation,
            IFoodWorld world)
        {
            if (save == null || save.Version != FoodSave.CurrentVersion) throw InvalidSave("schema");
            var candidate = new FoodActions(save.Attempt, save.Tick, definitions, participation, world);
            var claimed = new HashSet<(SubjectRef, int)>();
            var consumed = new HashSet<Guid>();
            foreach (var saved in save.Carcasses) candidate.RestoreCarcass(saved);
            foreach (var saved in save.Actions) candidate.RestoreAction(saved, claimed, consumed);
            foreach (var saved in save.Portions)
            {
                if (saved.InstanceId == Guid.Empty || saved.Tick != save.Tick || saved.Revision < 0 ||
                    !FoodIdentity.Valid(saved.Origin) || !FoodMath.Unit(saved.Freshness) ||
                    !FoodMath.Unit(saved.CookDose) || !FoodMath.Unit(saved.BurnDose) || consumed.Contains(saved.InstanceId) ||
                    string.IsNullOrWhiteSpace(saved.DefinitionId))
                    throw InvalidSave("portion");
                if (!definitions.Portions.TryGetValue(saved.DefinitionId, out var definition))
                    throw new KeyNotFoundException(saved.DefinitionId);
                var subject = new SubjectRef(SubjectKind.WorldObject, saved.InstanceId.ToString("D"), 0);
                var portion = new FoodPortion(saved, definition, candidate.ReadTemperature(subject));
                if (!candidate.portions.TryAdd(saved.InstanceId, portion)) throw InvalidSave("duplicate portion");
            }
            return candidate;
        }

        private void RestoreCarcass(CarcassSave saved)
        {
            var source = saved.Source;
            if (!FoodIdentity.Valid(source.Body, SubjectKind.Body) || !FoodIdentity.Valid(source.DeathKey) ||
                source.Tick < 0 || source.Tick > saved.Tick || saved.Tick > Tick ||
                !FoodMath.Unit(saved.Freshness) || deaths.ContainsKey(source.DeathKey) ||
                carcasses.ContainsKey(source.Body) || string.IsNullOrWhiteSpace(source.HarvestDefinitionId))
                throw InvalidSave("carcass");
            if (!definitions.Harvests.TryGetValue(source.HarvestDefinitionId, out var definition))
                throw new KeyNotFoundException(source.HarvestDefinitionId);
            if (saved.Destruction is ActionEffectKey destruction)
            {
                if (saved.RemainingOrdinals.Count != 0 || !FoodIdentity.Valid(destruction) ||
                    !dispositions.TryAdd(destruction, source.Body)) throw InvalidSave("disposition");
            }
            else if (saved.Tick != Tick) throw InvalidSave("carcass cursor");
            var available = new HashSet<int>();
            foreach (var row in definition.Rows) available.Add(row.Ordinal);
            foreach (int ordinal in saved.RemainingOrdinals)
                if (!available.Remove(ordinal)) throw InvalidSave("cut ordinal");

            if (latestBody.TryGetValue(source.Body.InstanceId, out var other))
            {
                bool older = source.Body.Generation < other.Source.Body.Generation;
                if (older ? !saved.Destruction.HasValue : !other.Destroyed) throw InvalidSave("body incarnation");
            }
            AddCarcass(new CarcassYield(saved, definition,
                saved.Destruction.HasValue ? null : ReadTemperature(source.Body)));
        }

        private void RestoreAction(in FoodActionSave saved, HashSet<(SubjectRef, int)> claimed, HashSet<Guid> consumed)
        {
            var request = saved.Request;
            if (!ValidRequest(request) || request.Tick > Tick ||
                saved.Result is < FoodResult.Accepted or > FoodResult.AlreadyCommitted ||
                saved.Result is FoodResult.Pending or FoodResult.AlreadyCommitted ||
                saved.Receipt.HasValue != (saved.Result == FoodResult.Accepted))
                throw InvalidSave("action");
            if (saved.Receipt is FoodCommitted receipt)
            {
                bool bodyAction = request.Target.Kind == SubjectKind.Body;
                if (!receipt.Key.Equals(FoodAction.EffectKey(request)) || receipt.Verb != request.Verb ||
                    !receipt.Actor.Equals(request.Execution.Driver) || !receipt.Target.Equals(request.Target) ||
                    !Nullable.Equals(receipt.Recipient, request.Recipient) ||
                    receipt.Tick <= request.Tick || receipt.Tick > Tick)
                    throw InvalidSave("receipt");
                if (bodyAction)
                {
                    if (!carcasses.TryGetValue(receipt.Target, out var carcass) || receipt.FoodInstanceId != Guid.Empty ||
                        receipt.Tick > carcass.Tick || !claimed.Add((receipt.Target, receipt.YieldOrdinal)))
                        throw InvalidSave("claimed row");
                    bool found = false;
                    foreach (var row in carcass.Definition.Rows)
                        if (row.Ordinal == receipt.YieldOrdinal && !carcass.Has(row)) found = true;
                    if (!found) throw InvalidSave("claimed row");
                }
                else if (receipt.YieldOrdinal != -1 || receipt.FoodInstanceId == Guid.Empty ||
                    request.Target.Generation != 0 || request.Target.InstanceId != receipt.FoodInstanceId.ToString("D") ||
                    request.Verb == FoodVerb.Eat && !consumed.Add(receipt.FoodInstanceId))
                    throw InvalidSave("exact portion");
            }
            if (!actions.TryAdd(request.Execution, new FoodAction(saved))) throw InvalidSave("duplicate execution");
        }

        private static ArgumentException InvalidSave(string field) => new("Invalid Food save: " + field);

        private void AddCarcass(CarcassYield carcass)
        {
            var body = carcass.Source.Body;
            carcasses.Add(body, carcass);
            deaths.Add(carcass.Source.DeathKey, carcass);
            if (!latestBody.TryGetValue(body.InstanceId, out var current) ||
                current.Source.Body.Generation < body.Generation)
                latestBody[body.InstanceId] = carcass;
        }

        private FoodResult FindCut(in FoodRequest request, CarcassYield carcass, out CutRow selected, out FoodAccess access)
        {
            selected = null;
            access = default;
            if (carcass.Destroyed) return FoodResult.Stale;
            FoodResult failure = FoodResult.Ineligible;
            foreach (var row in carcass.Definition.Rows)
            {
                if (!carcass.Has(row)) continue;
                if (request.Verb == FoodVerb.Butcher)
                {
                    selected = row;
                    return world.CheckAccess(request, row, Tick, out access);
                }
                if (row.FeedDietId == null) continue;
                var result = world.CheckAccess(request, row, Tick, out access);
                if (result == FoodResult.Accepted && access.DietDefinitionId == row.FeedDietId)
                {
                    selected = row;
                    return result;
                }
                if (result != FoodResult.Accepted) failure = result;
            }
            return failure;
        }

        private FoodResult AdvanceAction(FoodAction action)
        {
            var request = action.Request;
            if (!participation.Owns(request.Execution)) return FoodResult.Interrupted;
            if (request.Verb == FoodVerb.Offer && Tick >= action.Deadline) return FoodResult.Refused;

            CarcassYield carcass = null;
            if (action.Row != null &&
                (!carcasses.TryGetValue(request.Target, out carcass) || !carcass.Has(action.Row)))
                return FoodResult.Stale;
            if (action.Portion != Guid.Empty && !portions.ContainsKey(action.Portion)) return FoodResult.Stale;
            var result = world.CheckAccess(request, action.Row, Tick, out var access);
            if (result != FoodResult.Accepted) return result == FoodResult.Pending ? FoodResult.Stale : result;
            if (access.AccessRevision != action.AccessRevision || access.FoodInstanceId != action.Portion)
                return FoodResult.Interrupted;

            if (request.Verb != FoodVerb.Offer && Tick < action.Deadline) return FoodResult.Pending;

            result = CheckCondition(request, action.Row, carcass, access, out var portion, out var meal, out _);
            if (result != FoodResult.Accepted) return result;
            if (request.Verb == FoodVerb.Offer)
            {
                result = world.ReadOfferDecision(request, Tick);
                if (result != FoodResult.Accepted) return result;
            }

            var outputs = request.Verb == FoodVerb.Butcher ? PrepareOutputs(action, carcass) : Array.Empty<FoodOutput>();
            var commit = new FoodCommit(request, action.Key, action.Row?.Ordinal ?? -1, action.Portion, meal,
                Tick, access.WorldRevision);
            result = world.Commit(commit, outputs);
            if (result == FoodResult.Pending || result == FoodResult.AlreadyCommitted)
                throw new InvalidOperationException("Food received an unresolved or orphaned world commit.");
            if (result != FoodResult.Accepted) return result;

            carcass?.Take(action.Row);
            foreach (var output in outputs)
            {
                var saved = new FoodPortionSave(output.InstanceId, output.FoodDefinitionId, action.Key,
                    output.InitialFreshness01, 0, 0, Tick, 0);
                // This tick's thermal interval belonged to the carcass. The holder starts next tick.
                portions.Add(output.InstanceId, new FoodPortion(saved,
                    definitions.Portions[output.FoodDefinitionId], carcass.Temperature));
            }
            if (request.Verb == FoodVerb.Butcher)
                Emit(FoodTraceKind.Blood, request.Target, action.Key, Tick, carcass.Definition.Blood, 1);
            if (request.Verb == FoodVerb.Eat)
            {
                portions.Remove(portion.Id);
                Emit(FoodTraceKind.PortionScent, portion.Subject, null, Tick, default, 0, remove: true);
            }

            var receipt = new FoodCommitted(action.Key, request.Verb, request.Execution.Driver, request.Target,
                request.Recipient, action.Portion, action.Row?.Ordinal ?? -1, Tick);
            action.Receipt = receipt;
            commits.Add(receipt);
            return FoodResult.Accepted;
        }

        private FoodOutput[] PrepareOutputs(FoodAction action, CarcassYield carcass)
        {
            var ids = action.Row.OutputDefinitionIds;
            var outputs = new FoodOutput[ids.Count];
            for (int i = 0; i < outputs.Length; i++)
            {
                var definition = definitions.Portions[ids[i]];
                Guid id = FoodIdentity.PortionId(attempt, action.Key, i);
                if (portions.ContainsKey(id)) throw new InvalidOperationException("Food portion identity collision.");
                outputs[i] = new FoodOutput(id, definition.ItemId, definition.Id,
                    carcass.Temperature.Value.Celsius, carcass.Freshness);
            }
            return outputs;
        }

        private FoodResult CheckCondition(in FoodRequest request, CutRow row, CarcassYield carcass, in FoodAccess access,
            out FoodPortion portion, out MealEffect meal, out int duration)
        {
            portion = null;
            meal = default;
            duration = row?.DurationTicks ?? definitions.OfferTicks;

            if (carcass != null)
            {
                if (!carcass.Has(row) || access.FoodInstanceId != Guid.Empty) return FoodResult.Stale;
                if (!carcass.Temperature.HasValue || carcass.Temperature.Value.AmbientOnly) return FoodResult.Stale;
                if (request.Verb == FoodVerb.Butcher) return FoodResult.Accepted;
                var stage = carcass.Freshness == 0 ? FoodStage.Spoiled : FoodStage.Raw;
                return row.FeedDietId != null && access.DietDefinitionId == row.FeedDietId &&
                    definitions.Diets.TryGetValue(row.FeedDietId, out var feedDiet) &&
                    feedDiet.TryMeal(stage, carcass.Freshness, carcass.Temperature.Value, row.FeedSatiety, out meal)
                    ? FoodResult.Accepted : FoodResult.Ineligible;
            }
            if (!portions.TryGetValue(access.FoodInstanceId, out portion) || !portion.Subject.Equals(request.Target))
                return FoodResult.Stale;
            if (request.Verb == FoodVerb.Offer)
                return portion.Stage == FoodStage.Cooked ? FoodResult.Accepted : FoodResult.Ineligible;
            if (!portion.Temperature.HasValue || portion.Temperature.Value.AmbientOnly) return FoodResult.Stale;
            if (!definitions.Diets.TryGetValue(access.DietDefinitionId ?? "", out var diet)) return FoodResult.Ineligible;
            duration = diet.EatTicks;
            return diet.TryMeal(portion.Stage, portion.Freshness, portion.Temperature.Value, null, out meal)
                ? FoodResult.Accepted : FoodResult.Ineligible;
        }

        private void Finish(int index, FoodAction action, FoodResult result)
        {
            action.Result = result;
            active.RemoveAt(index);
            participation.Release(action.Request.Execution);
        }

        private void AdvanceCarcass(CarcassYield carcass)
        {
            if (carcass.Destroyed)
            {
                if (carcass.Tick == Tick)
                    Emit(FoodTraceKind.CarcassScent, carcass.Source.Body, null, Tick, default, 0, remove: true);
                return;
            }
            var previous = carcass.Temperature;
            var sample = ReadTemperature(carcass.Source.Body);
            carcass.Advance(Tick, sample);
            if (!sample.HasValue) MissingThermalIntervals++;
            if (sample.HasValue && (previous?.SiteRevision != sample.Value.SiteRevision || RefreshTraces))
                Emit(FoodTraceKind.CarcassScent, carcass.Source.Body, null, Tick,
                    carcass.Definition.Scent, carcass.Freshness, siteRevision: sample.Value.SiteRevision);
        }

        private void AdvancePortion(FoodPortion portion)
        {
            var previous = portion.Stage;
            var oldSample = portion.Temperature;
            bool wasHeating = portion.Heating;
            var sample = ReadTemperature(portion.Subject);
            portion.Advance(Tick, sample, out var cooked, out var burnt);
            if (cooked.HasValue)
            {
                RecordStage(portion, cooked.Value, previous);
                previous = FoodStage.Cooked;
            }
            if (burnt.HasValue)
            {
                RecordStage(portion, burnt.Value, previous);
                previous = FoodStage.Burnt;
            }
            bool changed = portion.Stage != previous;
            if (changed) RecordStage(portion, portion.Read(), previous);
            if (!sample.HasValue)
            {
                MissingThermalIntervals++;
                return;
            }

            bool refresh = changed || cooked.HasValue || burnt.HasValue || RefreshTraces ||
                oldSample?.SiteRevision != sample.Value.SiteRevision;
            if (refresh)
            {
                var scent = portion.Definition.Scent(portion.Stage);
                double freshness = portion.Stage == FoodStage.Spoiled ? 1 - portion.Freshness : portion.Freshness;
                double intensity = freshness * portion.Definition.ScentByTemperature.At(sample.Value.Celsius);
                Emit(FoodTraceKind.PortionScent, portion.Subject, null, Tick, scent, intensity,
                    siteRevision: sample.Value.SiteRevision);
            }
            if (portion.Heating && (refresh || !wasHeating))
            {
                var smoke = portion.ThermalStage == FoodStage.Burnt ? portion.Definition.BurntSmoke : portion.Definition.Smoke;
                Emit(FoodTraceKind.CookingSmoke, portion.Subject, null, Tick, smoke, 1,
                    siteRevision: sample.Value.SiteRevision);
            }
        }

        private FoodTemperature? ReadTemperature(in SubjectRef subject) =>
            world.TryReadTemperature(subject, Tick, out var sample) && FoodMath.Celsius(sample.Celsius) ? sample : null;

        private bool RefreshTraces => Tick % definitions.TraceRefreshTicks == 0;

        private void RecordStage(FoodPortion portion, in FoodRead state, FoodStage previous)
        {
            var key = new ActionEffectKey(portion.Origin.Execution, "food.stage/" + portion.Subject.InstanceId,
                (int)state.Stage, null);
            stages.Add(new FoodStageChanged(key, state, previous));
        }

        private void Emit(FoodTraceKind kind, in SubjectRef subject, ActionEffectKey? effect, long tick,
            FoodTraceSpec spec, double multiplier, bool remove = false, long? siteRevision = null)
        {
            if (Trace == null || !remove && spec.Strength == 0 && kind != FoodTraceKind.PortionScent) return;
            double intensity = FoodMath.Clamp01(spec.Strength * multiplier);
            if (intensity == 0 && kind is FoodTraceKind.PortionScent or FoodTraceKind.CarcassScent) remove = true;
            if (intensity > 0 || remove)
                traces.Add(new FoodTrace(kind, subject, effect, tick, spec, intensity, remove, siteRevision));
        }

        private void Dispatch()
        {
            // Stable projection order also holds after Restore rebuilds the state dictionaries.
            if (traces.Count > 1) traces.Sort(FoodTrace.Compare);
            if (stages.Count > 1) stages.Sort(FoodStageChanged.Compare);
            publishing = true;
            try
            {
                foreach (var trace in traces) Trace?.Invoke(trace);
                foreach (var stage in stages) StageChanged?.Invoke(stage);
                foreach (var commit in commits) Committed?.Invoke(commit);
                traces.Clear();
                stages.Clear();
                commits.Clear();
            }
            finally { publishing = false; }
        }

        private bool CanRead => !faulted && (!writing || publishing);

        private void RequireIdle()
        {
            if (writing || faulted) throw new InvalidOperationException("Food is publishing or the session requires recovery.");
        }

        private static bool ValidRequest(in FoodRequest request)
        {
            bool body = request.Verb is FoodVerb.Butcher or FoodVerb.FeedOnCarcass;
            return request.Verb is >= FoodVerb.Butcher and <= FoodVerb.Offer && request.Tick >= 0 &&
                request.Execution.Number >= 0 && FoodIdentity.Valid(request.Execution.Driver, SubjectKind.Agent) &&
                FoodIdentity.Valid(request.Target, body ? SubjectKind.Body : SubjectKind.WorldObject) &&
                (body ? request.EntryId == Guid.Empty : request.EntryId != Guid.Empty) &&
                (request.Verb == FoodVerb.Offer
                    ? request.Recipient is SubjectRef recipient && FoodIdentity.Valid(recipient, SubjectKind.Agent) &&
                        recipient.InstanceId != request.Execution.Driver.InstanceId
                    : !request.Recipient.HasValue);
        }
    }
}
