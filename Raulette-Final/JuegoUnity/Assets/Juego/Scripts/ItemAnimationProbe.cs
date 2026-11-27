#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Lacetania.Roulette
{
    public sealed class ItemAnimationProbe : MonoBehaviour
    {
        private void OnEnable() => Application.logMessageReceived += OnLog;
        private void OnDisable() => Application.logMessageReceived -= OnLog;
        private void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            { Debug.Log("[ItemQA] FAILED " + message); EditorApplication.Exit(1); }
        }

        private IEnumerator Start()
        {
            yield return null;
            var screen = FindFirstObjectByType<GameScreen>();
            screen.enabled = false;
            screen.StopAllCoroutines();
            var view = FindFirstObjectByType<TableView>();
            var state = new MatchState();
            state.StartMatch();
            state.round = 2; state.BeginRound();
            var kinds = new[] { ItemKind.Lupa, ItemKind.Bebida, ItemKind.Pildoras };
            for (int p = 0; p < 2; p++)
                foreach (var kind in kinds)
                {
                    view.ResetFigures();
                    state.currentPlayer = p;
                    state.players[p].items.Clear();
                    state.players[p].items.Add(kind);
                    view.RefreshItems(state);
                    view.SetSeat(p);
                    yield return new WaitForSeconds(.6f);
                    var actor = p == 0 ? view.guille : view.raul;
                    var initial = actor.rightHand.position;
                    int effects = 0;
                    bool done = false;
                    var model = view.itemSlots[p * 8].modelInstance;
                    StartCoroutine(Play());
                    float elapsed = 0;
                    bool captured = false;
                    while (!done && elapsed < 12f)
                    {
                        elapsed += Time.deltaTime;
                        if (!captured && elapsed >= (kind == ItemKind.Lupa ? 2.4f : kind == ItemKind.Bebida ? 3.7f : 2.5f))
                        {
                            var clone = actor.model.Find("Animacion_objeto_en_uso");
                            Check(clone != null, "Missing sampled item animation");
                            Check(actor.gameObject.activeInHierarchy && actor.GetComponentInChildren<SkinnedMeshRenderer>().enabled,
                                "Character hidden during item use");
                            var source = clone.GetComponentsInChildren<Transform>().First(t => t.name == "DEF-hand.L");
                            Debug.Log("[ItemQA] " + p + " " + kind + " left wrist alignment=" +
                                Vector3.Distance(source.position, actor.leftHand.position) +
                                " source=" + source.position + " target=" + actor.leftHand.position);
                            Check(Vector3.Distance(source.position, actor.leftHand.position) < .01f,
                                "Retargeted wrist separated from baked object trajectory");
                            Debug.Log("[ItemQA] head=" + actor.head.position + " bounds=" + actor.GetComponentInChildren<SkinnedMeshRenderer>().bounds);
                            Check(actor.head.position.y > 1.05f, "Character left the seated position");
                            var renderers = clone.GetComponentsInChildren<MeshRenderer>();
                            foreach (var renderer in renderers)
                                Check(renderer.sharedMaterials.All(m => m != null), "Missing item material");
                            Capture(view.tableCamera, $"J{p + 1}_{kind}");
                            captured = true;
                        }
                        var liveClone = actor.model.Find("Animacion_objeto_en_uso");
                        if (liveClone != null)
                            foreach (var body in liveClone.GetComponentsInChildren<Rigidbody>())
                                Check(body.worldCenterOfMass.y > -.15f, "Discarded item went through the floor");
                        yield return null;
                    }
                    Check(done && effects == 1, "Item did not finish exactly once: " + kind);
                    Check(Vector3.Distance(initial, actor.rightHand.position) < .005f, "Item did not restore seated pose");
                    Check(Vector3.Distance(view.tableCamera.transform.position, view.seats[p].position) < .06f,
                        "Item cinematic did not return the camera to the seat");
                    yield return null;
                    Check(actor.model.Find("Animacion_objeto_en_uso") == null, "Item animation leaked a clone");
                    Debug.Log("[ItemQA] PASS player=" + p + " kind=" + kind + " pose, materials, single cue and cleanup");

                    IEnumerator Play()
                    {
                        yield return view.PresentItemUse(model, kind, p, () => effects++);
                        done = true;
                    }
                }

            var selected = view.itemSlots[8].modelInstance;
            var running = StartCoroutine(view.PresentItemUse(selected, ItemKind.Pildoras, 1));
            yield return new WaitForSeconds(.8f);
            StopCoroutine(running);
            view.ResetFigures();
            yield return null;
            Check(GameObject.Find("Animacion_objeto_en_uso") == null, "Interrupted animation leaked objects");
            Debug.Log("[ItemQA] PASS interruption/reset");
            EditorApplication.Exit(0);
        }

        private static void Check(bool value, string message)
        {
            if (!value) throw new Exception(message);
        }

        private static void Capture(Camera camera, string name)
        {
            var rt = new RenderTexture(1280, 720, 24);
            camera.targetTexture = rt;
            camera.Render(); camera.Render();
            RenderTexture.active = rt;
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); image.Apply();
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../CapturasQA/AnimacionesObjetos"));
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), image.EncodeToPNG());
            camera.targetTexture = null; RenderTexture.active = null;
            Destroy(image); Destroy(rt);
        }
    }
}
#endif
