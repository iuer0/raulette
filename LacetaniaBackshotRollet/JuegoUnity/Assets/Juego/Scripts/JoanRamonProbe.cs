#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using SemestreFinal.Menu;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lacetania.Roulette
{
    public sealed class JoanRamonProbe : MonoBehaviour
    {
        private static readonly string Folder = Path.GetFullPath("../CapturasQA/JoanRamon");
        private void OnEnable() => Application.logMessageReceived += OnLog;
        private void OnDisable() => Application.logMessageReceived -= OnLog;
        private void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            { Debug.Log("[JoanQA] FAILED " + message + "\n" + stack); EditorApplication.Exit(1); }
        }
        private static void Check(bool condition, string message)
        { if (!condition) throw new Exception(message); }
        private IEnumerator Start()
        {
            Directory.CreateDirectory(Folder);
            DontDestroyOnLoad(gameObject);
            var roster = CharacterRoster.Load();
            int index = Array.FindIndex(roster.characters, c => c.id == "joan_ramon");
            Check(index >= 0 && roster.characters[index].portrait != null, "Joan Ramon has no selectable portrait");
            for (int seat = 0; seat < 2; seat++)
            {
                if (seat > 0) yield return SceneManager.LoadSceneAsync("MainMenu");
                yield return new WaitForSecondsRealtime(1f);
                var menu = FindFirstObjectByType<MenuController>();
                var bridge = FindFirstObjectByType<MenuConnection>();
                while (bridge.IntroRunning) yield return null;
                menu.Confirm(FindObjectsByType<MenuOption>(FindObjectsSortMode.None).First(o => o.OptionKind == MenuOption.Kind.Play));
                yield return new WaitForSecondsRealtime(.3f);
                var selection = bridge.Selection;
                selection.Select(seat == 0 ? index : 0);
                if (seat == 0 && !Application.isBatchMode)
                    ScreenCapture.CaptureScreenshot(Path.Combine(Folder, "Seleccion_JoanRamon.png"));
                yield return new WaitForSecondsRealtime(.3f);
                selection.Confirm();
                Check(!selection.CanChoose(selection.FirstChoice), "First selected character was not locked");
                yield return new WaitForSecondsRealtime(.3f);
                selection.Select(seat == 0 ? 1 : index);
                selection.Confirm();
                if (bridge.Tutorial.Visible)
                {
                    yield return new WaitForSecondsRealtime(.3f);
                    bridge.Tutorial.ReadPointer(new Vector2(-390,230));
                }
                yield return Until(() => SceneManager.GetActiveScene().name == "Juego", "game load");
                yield return null;
                var screen = FindFirstObjectByType<GameScreen>();
                while(screen.EntranceRunning)yield return null;
                screen.StopAllCoroutines(); screen.enabled = false;
                var view = FindFirstObjectByType<TableView>();
                view.ResetFigures();
                var actor = seat == 0 ? view.guille : view.raul;
                Check(actor.name.Contains("Joan_Ramon") && actor.GetComponent<WorldHotspot>().owner == seat, "Joan occupies the wrong seat");
                Check(actor.head.position.y > 1.1f && Vector3.Dot(actor.transform.up, Vector3.up) > .99f, "Joan is not seated upright");
                Check(Mathf.Sign(actor.transform.position.z) == (seat == 0 ? -1 : 1), "Joan's position is wrong");
                var hit = actor.GetComponent<PlayerHitEffect>();
                Check(hit.chair.name == "Silla_Jugador" + (seat + 1) && hit.defibrillator.character == actor &&
                    hit.defibrillator.contacts.All(c => c.IsChildOf(actor.model)), "Joan uses another character's chair or contacts");
                var setup = view.GetComponent<CharacterSeatSetup>();
                foreach (var entry in setup.available)
                    if (!view.players.Contains(entry.actor.transform))
                        Check(!entry.actor.gameObject.activeSelf && entry.actor.GetComponent<WorldHotspot>().owner == -1,
                            "Unselected character remains active or targetable");
                view.SetSeat(1 - seat);
                view.cameraRig.SetSeat(1 - seat, true);
                yield return new WaitForSecondsRealtime(.5f);
                Capture(view.tableCamera, "Joan_En_Asiento_" + (seat + 1));
                view.SetSeat(seat);
                view.cameraRig.SetSeat(seat, true);
                yield return new WaitForSecondsRealtime(.5f);
                var arms = seat == 0 ? view.firstPersonArms : view.firstPersonRaulArms;
                Check(arms.name.Contains("JoanRamon") && arms.gameObject.activeSelf, "Joan's first-person arms are missing");
                int shots = 0; bool finished = false;
                view.Fire(seat, seat, true, 1, () => shots++, () => finished = true);
                yield return new WaitForSecondsRealtime(2.1f);
                Capture(view.tableCamera, "Joan_Disparo_Propio_" + (seat + 1));
                yield return Until(() => finished, "self-shot and reanimation");
                Check(shots == 1, "Self-shot was duplicated");
                view.ResetFigures();
                foreach (var kind in new[] { ItemKind.Lupa, ItemKind.Bebida, ItemKind.Pildoras })
                {
                    var state = new MatchState(); state.StartMatch();
                    state.players[seat].items.Clear(); state.players[seat].items.Add(kind);
                    view.RefreshItems(state); view.SetSeat(seat);
                    int uses = 0;
                    bool itemDone = false;
                    StartCoroutine(Use());
                    yield return new WaitForSecondsRealtime(kind == ItemKind.Bebida ? 3.7f : 2.6f);
                    Check(actor.gameObject.activeInHierarchy && actor.head.position.y > 1.1f, "Joan disappeared during item use");
                    Capture(view.tableCamera, "Joan_" + kind + "_" + (seat + 1));
                    yield return Until(() => itemDone, "item " + kind);
                    Check(uses == 1, "Item cue was missing or duplicated");
                    IEnumerator Use()
                    {
                        yield return view.PresentItemUse(view.itemSlots[seat * 8].modelInstance, kind, seat, () => uses++);
                        itemDone = true;
                    }
                }
                typeof(GameScreen).GetMethod("NewMatch", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(screen, null);
                Check((seat == 0 ? CharacterSession.PlayerOne : CharacterSession.PlayerTwo) == "joan_ramon" &&
                    actor.head.position.y > 1.1f, "Replay changed Joan's selection or pose");
                Debug.Log("[JoanQA] PASS seat=" + seat + " selection, portrait, orientation, arms, self-shot, reanimation, all three items and replay");
            }
            EditorApplication.Exit(0);
        }

        private static IEnumerator Until(Func<bool> condition, string label)
        {
            float end = Time.unscaledTime + 13;
            while (!condition() && Time.unscaledTime < end) yield return null;
            Check(condition(), "Timeout: " + label);
        }
        private static void Capture(Camera camera, string name)
        {
            var rt = new RenderTexture(1280, 720, 24);
            camera.targetTexture = rt; camera.Render(); camera.Render();
            RenderTexture.active = rt;
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); image.Apply();
            File.WriteAllBytes(Path.Combine(Folder, name + ".png"), image.EncodeToPNG());
            camera.targetTexture = null; RenderTexture.active = null;
            Destroy(image); Destroy(rt);
        }
    }
}
#endif
