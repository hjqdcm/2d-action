using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SlashDemo.Editor
{
    public static class MovementPresentationValidation
    {
        const string RunKey = "SlashDemo.CheckMovementPresentation";

        public static void RunBatch()
        {
            SessionState.SetBool(RunKey, true);
            RunInPlayMode();
        }

        [InitializeOnLoadMethod]
        static void RunInPlayMode()
        {
            if (!Application.isBatchMode || !SessionState.GetBool(RunKey, false)) return;
            double ready = EditorApplication.timeSinceStartup + 3;
            double deadline = ready + 45;
            bool starting = false;
            int lastFrame = -1, frame = 0, physicsHolds = 0, visualHolds = 0, gaitHolds = 0;
            Vector2 previousPhysics = default, previousVisual = default;
            Vector3 previousCamera = default;
            float previousBob = 0, cameraError = 0, maximumStepError = 0;
            Keyboard keyboard = null;
            var backgroundBehavior = InputSystem.settings.backgroundBehavior;
            var editorInputBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            EditorApplication.update += Tick;

            void Tick()
            {
                try
                {
                    if (EditorApplication.timeSinceStartup > deadline)
                        throw new InvalidOperationException("Movement validation timed out.");
                    if (!EditorApplication.isPlaying)
                    {
                        if (starting || EditorApplication.isCompiling || EditorApplication.isUpdating
                            || EditorApplication.timeSinceStartup < ready) return;
                        starting = true;
                        EditorSceneManager.OpenScene(SlashDemoTools.ScenePath);
                        EditorApplication.isPlaying = true;
                        return;
                    }
                    if (Time.frameCount < 8 || Time.frameCount == lastFrame) return;
                    var arena = UnityEngine.Object.FindAnyObjectByType<SlashArena>();
                    if (arena == null || arena.Player == null) return;
                    lastFrame = Time.frameCount;

                    // Run at 120 presentation samples per second against the scene's 50 Hz physics.
                    var player = arena.Player;
                    var body = player.GetComponent<Rigidbody2D>();
                    var model = player.GetComponent<HeroAppearance>()?.ContinuousModel;
                    if (model == null) return;
                    if (frame == 0)
                    {
                        SessionState.EraseBool(RunKey);
                        Time.captureFramerate = 120;
                        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                        InputSystem.settings.editorInputBehaviorInPlayMode =
                            InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                        keyboard = InputSystem.AddDevice<Keyboard>();
                        InputSystem.onBeforeUpdate += DriveMovement;
                    }
                    Vector2 visual = player.transform.position;
                    Vector2 physics = body.position;
                    Vector3 camera = arena.WorldCamera.transform.position;
                    if (frame >= 20)
                    {
                        Vector2 visualStep = visual - previousVisual;
                        if ((physics - previousPhysics).sqrMagnitude < 1e-8f) physicsHolds++;
                        if (visualStep.sqrMagnitude < 1e-8f) visualHolds++;
                        if (Mathf.Abs(model.Bob - previousBob) < 1e-7f) gaitHolds++;
                        cameraError = Mathf.Max(cameraError, ((Vector2)(camera - previousCamera) - visualStep).magnitude);
                        maximumStepError = Mathf.Max(maximumStepError,
                            Mathf.Abs(visualStep.x - body.linearVelocity.x * Time.deltaTime));
                    }
                    previousPhysics = physics;
                    previousVisual = visual;
                    previousCamera = camera;
                    previousBob = model.Bob;
                    if (++frame < 70) return;
                    Debug.Log($"MOVEMENT_PRESENTATION physics holds={physicsHolds}, visual holds={visualHolds}, "
                        + $"gait holds={gaitHolds}, camera step error={cameraError:F6}, max visual step error={maximumStepError:F6}");
                    if (physicsHolds < 15 || visualHolds > 0 || gaitHolds > 2 || cameraError > .001f
                        || maximumStepError > .002f)
                        throw new InvalidOperationException("Movement samples are out of sync with the render frames.");
                    Finish(0);
                }
                catch (Exception error)
                {
                    Debug.LogException(error);
                    Finish(1);
                }
            }

            void DriveMovement()
            {
                InputState.Change(keyboard, new KeyboardState(Key.D));
                keyboard.MakeCurrent();
            }

            void Finish(int exitCode)
            {
                EditorApplication.update -= Tick;
                InputSystem.onBeforeUpdate -= DriveMovement;
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = backgroundBehavior;
                InputSystem.settings.editorInputBehaviorInPlayMode = editorInputBehavior;
                Time.captureFramerate = 0;
                EditorApplication.Exit(exitCode);
            }
        }
    }
}
