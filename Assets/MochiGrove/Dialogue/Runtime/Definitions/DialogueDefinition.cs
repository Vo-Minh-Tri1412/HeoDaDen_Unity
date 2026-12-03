using System;
using System.Collections.Generic;
using MochiGrove.Dialogue.Runtime.Ports;
using UnityEngine;

namespace MochiGrove.Dialogue.Runtime.Definitions
{
    [Serializable]
    public sealed class DialogueDefinition
    {
        [SerializeField] private string id;
        [SerializeField] private string hookId;
        [SerializeField] private DialogueMode mode;
        [SerializeField] private int priority = 20;
        [SerializeField] private string accessVoiceProfileId;
        [SerializeField] private string entryNodeId;
        [SerializeField] private DialogueNode[] nodes = Array.Empty<DialogueNode>();
        [SerializeField] private DialogueConditionGroup[] conditions = Array.Empty<DialogueConditionGroup>();
        [SerializeReference] private DialogueNode inviteCue;
        [SerializeField] private double cooldownSeconds = 10;
        [SerializeField] private bool once;
        [SerializeField] private double deadlineSeconds = 45;
        [SerializeField] private double graceSeconds = 0.5;
        [SerializeField] private bool requireQualifiedChannel = true;

        public string Id => id;
        public string HookId => hookId;
        public DialogueMode Mode => mode;
        public int Priority => priority;
        public string AccessVoiceProfileId => accessVoiceProfileId;
        public string EntryNodeId => entryNodeId;
        public IReadOnlyList<DialogueNode> Nodes => nodesView ??= Array.AsReadOnly(nodes ?? Array.Empty<DialogueNode>());
        public IReadOnlyList<DialogueConditionGroup> Conditions => conditionsView ??= Array.AsReadOnly(conditions ?? Array.Empty<DialogueConditionGroup>());
        public DialogueNode InviteCue => inviteCue;
        public double CooldownSeconds => cooldownSeconds;
        public bool Once => once;
        public double DeadlineSeconds => deadlineSeconds;
        public double GraceSeconds => graceSeconds;
        public bool RequireQualifiedChannel => requireQualifiedChannel;
        [NonSerialized] private IReadOnlyList<DialogueNode> nodesView;
        [NonSerialized] private IReadOnlyList<DialogueConditionGroup> conditionsView;
        public DialogueDefinition(string id, string hookId, DialogueMode mode, int priority, string accessVoiceProfileId, string entryNodeId, DialogueNode[] nodes, DialogueConditionGroup[] conditions = null, DialogueNode inviteCue = null, double cooldownSeconds = 10, bool once = false, double deadlineSeconds = 45, double graceSeconds = 0.5, bool requireQualifiedChannel = true)
        {
            this.id = id;
            this.hookId = hookId;
            this.mode = mode;
            this.priority = priority;
            this.accessVoiceProfileId = accessVoiceProfileId;
            this.entryNodeId = entryNodeId;
            this.nodes = nodes == null ? Array.Empty<DialogueNode>() : (DialogueNode[])nodes.Clone();
            this.conditions = conditions == null ? Array.Empty<DialogueConditionGroup>() : (DialogueConditionGroup[])conditions.Clone();
            this.inviteCue = inviteCue;
            this.cooldownSeconds = cooldownSeconds;
            this.once = once;
            this.deadlineSeconds = deadlineSeconds;
            this.graceSeconds = graceSeconds;
            this.requireQualifiedChannel = requireQualifiedChannel;
        }
    }
}
