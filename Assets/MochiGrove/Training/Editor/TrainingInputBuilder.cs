using System.IO;
using MochiGrove.Gameplay.Runtime.Input;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
namespace MochiGrove.Training.Editor
{
    public static class TrainingInputBuilder
    {
        public static GameplayInputBindings Build()
        {
            string path = TrainingAssetFiles.Authoring + "/TrainingControls.inputactions";
            TrainingAssetFiles.EnsureFolder(TrainingAssetFiles.Authoring);
            if (!File.Exists(path))
            {
                var source = ScriptableObject.CreateInstance<InputActionAsset>(); source.name = "TrainingControls";
                var game = source.AddActionMap("Gameplay");
                var move = game.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
                move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
                game.AddAction("Look", InputActionType.Value, "<Mouse>/delta", expectedControlLayout: "Vector2");
                game.AddAction("Attack", InputActionType.Button, "<Mouse>/leftButton");
                game.AddAction("Aim", InputActionType.Button, "<Mouse>/rightButton");
                game.AddAction("Draw", InputActionType.Button, "<Keyboard>/q");
                game.AddAction("Jump", InputActionType.Button, "<Keyboard>/space");
                game.AddAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
                game.AddAction("Dodge", InputActionType.Button, "<Keyboard>/leftAlt");
                source.AddActionMap("System").AddAction("Pause", InputActionType.Button, "<Keyboard>/escape");
                var ui = source.AddActionMap("UI");
                ui.AddAction("Point", InputActionType.PassThrough, "<Pointer>/position", expectedControlLayout: "Vector2");
                ui.AddAction("Click", InputActionType.PassThrough, "<Mouse>/leftButton", expectedControlLayout: "Button");
                ui.AddAction("Submit", InputActionType.Button, "<Keyboard>/enter");
                ui.AddAction("Cancel", InputActionType.Button, "<Keyboard>/escape");
                ui.AddAction("Navigate", InputActionType.Value, expectedControlLayout: "Vector2").AddCompositeBinding("2DVector")
                    .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow").With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
                File.WriteAllText(path, source.ToJson()); UnityEngine.Object.DestroyImmediate(source);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(path);
            return TrainingAssetFiles.CreateOnce(TrainingAssetFiles.Authoring + "/InputBindings.asset", () =>
            {
                var bindings = ScriptableObject.CreateInstance<GameplayInputBindings>();
                TrainingAuthoring.Reference(bindings, "actions", actions);
                foreach (string field in new[] { "move", "look", "attack", "aim", "draw", "jump", "sprint", "pause", "dodge" })
                {
                    string action = (field == "pause" ? "System/" : "Gameplay/") + char.ToUpperInvariant(field[0]) + field.Substring(1);
                    var reference = TrainingAssetFiles.CreateOnce(TrainingAssetFiles.Authoring + "/InputRefs/" + field + ".asset",
                        () => InputActionReference.Create(actions.FindAction(action, true)));
                    TrainingAuthoring.Reference(bindings, field, reference);
                }
                bindings.Validate(); return bindings;
            });
        }
    }
}
