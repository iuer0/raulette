using System;
using Lacetania.Roulette;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

namespace Lacetania.Editor
{
    public static class ValidatePlayableProject
    {
        public static void RebuildAndCapture()
        {
            BuildPlayableProject.Build();
            CaptureViews();
        }

        public static void RebuildAndValidate()
        {
            BuildPlayableProject.Build();
            Validate();
        }

        public static void BuildFullRelease()
        {
            BuildPlayableProject.Build();
            BuildWindows();
        }

        [MenuItem("Lacetania/Capturar vistas de mesa")]
        public static void CaptureViews()
        {
            EditorSceneManager.OpenScene("Assets/Juego/Scenes/Juego.unity", OpenSceneMode.Single);
            var view = UnityEngine.Object.FindFirstObjectByType<TableView>();
            Check(view != null && view.tableCamera != null, "Cámara de mesa ausente");
            if (view.muzzleFlash != null) view.muzzleFlash.gameObject.SetActive(false);
            if (view.flashLight != null) view.flashLight.enabled = false;
            var preview = new MatchState(); preview.StartMatch();
            foreach (var contestant in preview.players)
            {
                contestant.items.Clear();
                foreach (ItemKind kind in Enum.GetValues(typeof(ItemKind))) contestant.items.Add(kind);
            }
            view.ShowLoadPreview(preview);
            view.RefreshItems(preview);
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../CapturasQA"));
            Directory.CreateDirectory(folder);
            for (int player = 0; player < 2; player++)
            {
                view.SetSeat(player);
                var rt = new RenderTexture(1280, 720, 24);
                view.tableCamera.targetTexture = rt;
                // The first URP frame may still have uninitialized lights.
                view.tableCamera.Render();
                view.tableCamera.Render();
                RenderTexture.active = rt;
                var texture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                texture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                texture.Apply();
                File.WriteAllBytes(Path.Combine(folder, "Mesa_J" + (player + 1) + ".png"), texture.EncodeToPNG());
                view.tableCamera.targetTexture = null;
                RenderTexture.active = null;
                UnityEngine.Object.DestroyImmediate(texture);
                UnityEngine.Object.DestroyImmediate(rt);
            }
            Debug.Log("[Lacetania] Capturas creadas en " + folder);
        }

        [MenuItem("Lacetania/Compilar Windows")]
        public static void BuildWindows()
        {
            Validate();
            string location = Path.GetFullPath(Path.Combine(Application.dataPath, "../../JuegoWindows/UltimaBala.exe"));
            Directory.CreateDirectory(Path.GetDirectoryName(location));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/SemestreFinal/Scenes/MainMenu.unity", "Assets/SemestreFinal/Scenes/AulaProfesores.unity", "Assets/Juego/Scenes/Juego.unity" },
                locationPathName = location,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            Check(report.summary.result == BuildResult.Succeeded, "La compilación de Windows falló: " + report.summary.result);
            Debug.Log("[Lacetania] Ejecutable Windows creado: " + location);
        }

        [MenuItem("Lacetania/Validar juego")]
        public static void Validate()
        {
            var game = EditorSceneManager.OpenScene("Assets/Juego/Scenes/Juego.unity", OpenSceneMode.Single);
            var screen = UnityEngine.Object.FindFirstObjectByType<GameScreen>();
            Check(screen != null && screen.tableView != null && screen.audioManager != null, "Sistemas de juego sin asignar");
            Check(screen.tableView.gun != null && screen.tableView.players[0] != null && screen.tableView.players[1] != null, "Visuales principales sin asignar");
            Check(screen.tableView.tableCamera != null && screen.tableView.seats.Length == 2 &&
                  screen.tableView.itemSlots != null && screen.tableView.itemSlots.Length == 16,
                  "Controles de mesa sin asignar");
            Check(screen.tableView.cameraRig != null && screen.tableView.lifeTokens != null &&
                  screen.tableView.lifeTokens.Length == 12 && screen.tableView.lifeBars.Length == 2,
                  "Cámara cinematográfica o vidas físicas sin asignar");
            Check(screen.tableView.selfHitOverlay != null &&
                  screen.tableView.players[0].GetComponent<PlayerHitEffect>() != null &&
                  screen.tableView.players[1].GetComponent<PlayerHitEffect>() != null,
                  "Efectos de impacto propios o del rival sin asignar");
            Check(screen.tableView.gunModel != null &&
                  screen.tableView.gunModel.GetComponentInChildren<Renderer>() != null,
                  "El modelo suministrado de la pistola no está colocado");
            Check(screen.tableView.muzzleFlash != null && screen.tableView.flashLight != null &&
                  screen.tableView.muzzleFlash.parent == screen.tableView.gunModel &&
                  screen.tableView.flashLight.range <= .75f && screen.tableView.flashLight.intensity <= 3f,
                  "El fogonazo no está acoplado a la boca del arma o ilumina demasiado la mesa");
            Check(screen.tableView.liveShellMaterial != null && screen.tableView.blankShellMaterial != null &&
                  screen.tableView.liveShellMaterial.mainTexture != null &&
                  screen.tableView.blankShellMaterial.mainTexture != null,
                  "Balas rojas/azules sin la textura suministrada");
            Check(screen.tableView.itemModels != null && screen.tableView.itemModels.Length == 7,
                  "Inventario de modelos incompleto");
            for (int item = 0; item < 7; item++)
                Check(screen.tableView.itemModels[item] != null, "Modelo de objeto ausente: " + (ItemKind)item);
            Check(screen.tableView.players[0].name.Contains("Hinata") &&
                  screen.tableView.players[1].name.Contains("T34") &&
                  screen.tableView.players[0].GetComponentInChildren<Renderer>(true) != null &&
                  screen.tableView.players[1].GetComponentInChildren<Renderer>(true) != null &&
                  screen.tableView.players[0].GetComponent<HinataIdleAnimation>() != null,
                  "Personajes suministrados sin colocar");
            Check(GameObject.Find("Plataforma_tanque") == null &&
                  screen.tableView.firstPersonArms != null &&
                  screen.tableView.firstPersonArms.GetComponentInChildren<Renderer>(true) != null,
                  "La tarima del tanque sigue presente o faltan los brazos visibles de J1");
            for (int p = 0; p < 2; p++)
            {
                var renderers = screen.tableView.players[p].GetComponentsInChildren<Renderer>(true);
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers)
                {
                    bounds.Encapsulate(renderer.bounds);
                    foreach (var material in renderer.sharedMaterials)
                        Check(material != null && material.mainTexture != null,
                              "Personaje sin textura: J" + (p + 1));
                }
                Check(p == 0 ? bounds.center.z < -1.3f : bounds.center.z > 1.8f,
                      "El modelo de J" + (p + 1) + " está fuera de su asiento");
                Check(bounds.size.x < 2.9f && bounds.max.y < 2.65f && bounds.min.y > -.25f,
                      "Escala incorrecta del modelo de J" + (p + 1));
            }
            Check(screen.tableView.itemModels[(int)ItemKind.Porro].name == "Cigarrillo" &&
                  screen.tableView.itemMaterials[(int)ItemKind.Porro].mainTexture != null &&
                  screen.tableView.itemModels[(int)ItemKind.Porro].GetComponent<MeshFilter>().sharedMesh.vertexCount >= 64 &&
                  screen.tableView.itemModels[(int)ItemKind.Porro].GetComponent<MeshFilter>().sharedMesh.bounds.size.y > .9f,
                  "Cigarrillo suministrado o textura sin asignar");
            var ammoPreview = new MatchState(); ammoPreview.StartMatch();
            screen.tableView.ShowLoadPreview(ammoPreview);
            Check(screen.tableView.bulletProps[0].gameObject.activeSelf, "Las balas no aparecen durante la carga");
            screen.tableView.HideLoadPreview();
            foreach (var shell in screen.tableView.bulletProps)
                Check(!shell.gameObject.activeSelf, "Las balas siguen visibles durante el turno");
            for (int player = 0; player < 2; player++)
            {
                screen.tableView.SetSeat(player);
                Physics.SyncTransforms();
                CheckRay(screen.tableView.tableCamera, screen.tableView.gun.position + Vector3.up * .16f,
                         WorldHotspot.Role.Gun, "Arma fuera de alcance");
                var ownTarget = UnityEngine.Object.FindObjectsByType<WorldHotspot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var spot in ownTarget)
                    if (spot.role == WorldHotspot.Role.SelfTarget && spot.owner == player)
                        CheckRay(screen.tableView.tableCamera, spot.transform.position + Vector3.up * .02f,
                                 WorldHotspot.Role.SelfTarget, "Marca propia inaccesible");
                CheckRay(screen.tableView.tableCamera, screen.tableView.players[1 - player].position + Vector3.up * 1.5f,
                         WorldHotspot.Role.Body, "Rival inaccesible");
                CheckRay(screen.tableView.tableCamera, screen.tableView.itemSlots[player * 8].transform.position + Vector3.up * .03f,
                         WorldHotspot.Role.Item, "Objeto propio inaccesible");
                CheckRay(screen.tableView.tableCamera, screen.tableView.itemSlots[player * 8].transform.position + Vector3.up * .14f,
                         WorldHotspot.Role.Item, "Modelo del objeto propio inaccesible");
                CheckRay(screen.tableView.tableCamera, screen.tableView.itemSlots[(1 - player) * 8].transform.position + Vector3.up * .03f,
                         WorldHotspot.Role.Item, "Objeto rival inaccesible");
            }
            Check(screen.audioManager.gameMusic != null && screen.audioManager.alternateGameMusic != null &&
                  screen.audioManager.gameMusic != screen.audioManager.alternateGameMusic &&
                  screen.audioManager.shotLive != null && screen.audioManager.shotLive.length < .8f &&
                  screen.audioManager.shotBlank != null,
                  "Música de partida o sonidos de disparo sin asignar");
            CheckNoMissingScripts(game);
            var menu = EditorSceneManager.OpenScene("Assets/SemestreFinal/Scenes/MainMenu.unity", OpenSceneMode.Single);
            var bridge = UnityEngine.Object.FindFirstObjectByType<MenuConnection>();
            Check(bridge != null && bridge.controller != null && bridge.menuMusic != null, "Conexión del menú incompleta");
            var options = new SerializedObject(bridge.controller).FindProperty("options");
            Check(options != null && options.arraySize >= 2, "Opciones del menú perdidas");
            foreach (var label in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Check(label.font != null, "Fuente de menú perdida: " + label.name);
            CheckNoMissingScripts(menu);
            // Menú, aula de profesores (llegada) y partida.
            Check(EditorBuildSettings.scenes.Length == 3 && Array.TrueForAll(EditorBuildSettings.scenes, s => s.enabled), "Escenas no incluidas en la compilación");
            Check(screen.tableView.bulletProps != null && screen.tableView.bulletProps.Length == 8, "Balas visuales no asignadas");

            var rules = new MatchState(); rules.StartMatch();
            rules.magazine.Clear(); rules.magazine.Add(Shell.Blank); rules.magazine.Add(Shell.Live);
            int first = rules.currentPlayer;
            rules.Shoot(true);
            Check(rules.currentPlayer == first && rules.players[first].health == rules.players[first].maxHealth, "Fogueo propio no conservó turno");
            rules.Shoot(false);
            Check(rules.players[1 - first].health == rules.players[1 - first].maxHealth - 1, "Bala real no dañó al rival");
            rules = new MatchState(); rules.StartMatch();
            rules.players[0].items.Clear(); rules.players[1].items.Clear();
            rules.players[0].items.Add(ItemKind.Adrenalina);
            rules.players[1].items.Add(ItemKind.Esposas);
            Check(rules.StealAndUse(0) && rules.skipNext[1] && rules.players[0].items.Count == 0 && rules.players[1].items.Count == 0,
                  "Adrenalina no robó y usó las esposas");
            rules.magazine.Clear(); rules.magazine.Add(Shell.Live);
            rules.Shoot(false);
            Check(rules.currentPlayer == 0, "Esposas no saltaron el turno rival");

            for (int run = 0; run < 100; run++)
            {
                var m = new MatchState(); m.StartMatch();
                for (int step = 0; step < 600 && !m.MatchOver; step++)
                {
                    Check(m.currentPlayer == 0 || m.currentPlayer == 1, "Turno fuera de rango");
                    Check(m.players[0].health >= 0 && m.players[1].health >= 0, "Vida negativa");
                    if (m.awaitingNextRound) { m.BeginRound(); continue; }
                    if (m.awaitingReload) { m.LoadMagazine(); continue; }
                    if (m.players[m.currentPlayer].items.Count > 0 && UnityEngine.Random.value < .20f)
                    {
                        int index = UnityEngine.Random.Range(0, m.players[m.currentPlayer].items.Count);
                        if (m.players[m.currentPlayer].items[index] != ItemKind.Adrenalina) m.UseItem(m.currentPlayer, index);
                    }
                    else m.Shoot(UnityEngine.Random.value < .30f);
                }
                Check(m.MatchOver, "Una partida simulada no terminó");
                Check(m.winner == 0 || m.winner == 1, "Ganador inválido");
            }
            Debug.Log("[Lacetania] Validación completa: escenas, referencias, audio, scripts y 100 partidas simuladas.");
        }

        private static void CheckNoMissingScripts(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
                foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                    Check(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject) == 0,
                          "Script perdido: " + transform.name);
        }
        private static void CheckRay(Camera camera, Vector3 point, WorldHotspot.Role expected, string issue)
        {
            Ray ray = new Ray(camera.transform.position, (point - camera.transform.position).normalized);
            Check(Physics.Raycast(ray, out RaycastHit hit, 20f) &&
                  hit.collider.GetComponentInParent<WorldHotspot>()?.role == expected,
                  issue + (hit.collider != null ? " (toca " + hit.collider.name + ")" : ""));
        }
        private static void Check(bool condition, string issue)
        {
            if (!condition) throw new Exception("[Lacetania] " + issue);
        }
    }
}
