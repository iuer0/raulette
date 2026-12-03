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
            CaptureViews();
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
            string location = Path.GetFullPath(Path.Combine(Application.dataPath, "../../JuegoWindows/Raulette.exe"));
            Directory.CreateDirectory(Path.GetDirectoryName(location));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/SemestreFinal/Scenes/MainMenu.unity", "Assets/Juego/Scenes/Juego.unity" },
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
            Check(GameObject.Find("Aula_Profesores_Referencia") != null && GameObject.Find("Mesa_De_Juego") != null,
                  "Falta el aula importada o su mesa de juego");
            Check(GameObject.Find("Mesa_tablero") == null && GameObject.Find("Pared_trasera") == null &&
                  GameObject.Find("Rival_Profesor") == null && GameObject.Find("Jugador1_Placeholder") == null,
                  "Escenario provisional o personaje duplicado presentes");
            var board=GameObject.Find("Mesa_De_Juego").transform.Find("Tablero").GetComponent<Renderer>().bounds;
            Check(Mathf.Abs(board.size.x-1.05f)<.01f && Mathf.Abs(board.size.z-1.30f)<.01f &&
                  Mathf.Abs(board.max.y-.9005f)<.01f,"La escala real del aula ha cambiado");
            foreach(var slot in screen.tableView.itemSlots)
                Check(Mathf.Abs(slot.transform.position.x)<.4f && Mathf.Abs(slot.transform.position.z)<.52f,
                      "Objeto fuera de la nueva mesa");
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
            for (int item = 1; item < 7; item++)
                Check(screen.tableView.itemModels[item] != null, "Modelo de objeto ausente: " + (ItemKind)item);
            Check(screen.tableView.players[0].name.Contains("Guille_Final") && screen.tableView.guille != null &&
                  screen.tableView.guille.take != null && screen.tableView.guille.animatedGun != null &&
                  screen.tableView.guille.opponent == screen.tableView.players[1] &&
                  screen.tableView.guille.flash != null && screen.tableView.guille.flashLight != null &&
                  screen.tableView.players[1].name.Contains("Raul_Final") &&
                  screen.tableView.raul != null && screen.tableView.raul.take != null &&
                  screen.tableView.raul.animatedGun != null && screen.tableView.raul.head != null &&
                  screen.tableView.raul.rightUpperArm != null && screen.tableView.raul.rightForearm != null &&
                  screen.tableView.raul.rightHand != null && screen.tableView.raul.muzzle != null &&
                  screen.tableView.raul.muzzleAim != null && screen.tableView.firstPersonRaulArms != null &&
                  screen.tableView.raul.flash != null && screen.tableView.raul.flashLight != null &&
                  Mathf.Abs(screen.tableView.raul.take.length - 103f / 30f) < .08f,
                  "Modelo final de Raúl o animación incompletos");
            Check(GameObject.Find("Jugador_2_T34") == null && GameObject.Find("Plataforma_tanque") == null &&
                  !screen.tableView.players[1].GetComponent<PlayerHitEffect>().isVehicle &&
                  screen.tableView.firstPersonArms != null,
                  "El tanque provisional sigue en la escena o faltan los brazos de J1");
            for (int p = 0; p < 2; p++)
            {
                var renderers = screen.tableView.players[p].GetComponentsInChildren<Renderer>(true);
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers)
                {
                    bounds.Encapsulate(renderer.bounds);
                    foreach (var material in renderer.sharedMaterials)
                        Check(material != null && material.shader != null && material.shader.isSupported,
                              "Material de personaje inválido: J" + (p + 1));
                }
                Check(p == 0 ? bounds.center.z < -.7f : bounds.center.z > .7f,
                      "El modelo de J" + (p + 1) + " está fuera de su asiento");
                Check(bounds.size.x < 2.9f && bounds.max.y < 2.65f && bounds.min.y > (p == 1 ? -.4f : -.25f),
                      "Escala incorrecta del modelo de J" + (p + 1));
            }
            var guilleSkin=screen.tableView.guille.model.GetComponentInChildren<SkinnedMeshRenderer>();
            Check(guilleSkin != null && guilleSkin.bones.Length > 20 && guilleSkin.sharedMesh.vertexCount > 1000,
                  "Malla o esqueleto de Guille incompletos");
            foreach (string name in new[] { "Cabeza Seca", "Material.004", "Logo_Pierna", "Nuca_NuevoColor" })
                Check(Array.Exists(guilleSkin.sharedMaterials, material =>
                    material != null && material.name == name && material.mainTexture != null),
                    "Textura de Guille V2.5 ausente: " + name);
            foreach (var actor in new[] { screen.tableView.guille, screen.tableView.raul })
            {
                var muzzle = actor.flash.GetComponent<MuzzleParticles>();
                Check(muzzle != null && muzzle.fireMaterial != null && muzzle.smokeMaterial != null && muzzle.burstLight == actor.flashLight,
                      "Efecto de partículas del arma incompleto");
                Check(actor.flash.GetComponentsInChildren<MeshRenderer>(true).Length == 0, "Fogonazo geométrico antiguo presente");
                var hit = actor.GetComponent<PlayerHitEffect>();
                Check(hit.chair != null && hit.defibrillator != null && hit.defibrillator.character == actor &&
                      hit.defibrillator.contacts.Length == 2 && hit.defibrillator.contacts[0] != null && hit.defibrillator.contacts[1] != null &&
                      hit.defibrillator.cameraRig == screen.tableView.cameraRig, "Silla o desfibrilador sin conectar");
                foreach (var paddle in hit.defibrillator.paddles)
                    Check(paddle.GetComponentInChildren<MeshRenderer>() != null, "Malla de pala ausente tras guardar la escena");
            }
            Check(UnityEngine.Object.FindFirstObjectByType<LampFlicker>() != null, "Parpadeo ambiental ausente");
            Check(screen.tableView.itemModels[(int)ItemKind.Porro].name == "Cigarrillo" &&
                  screen.tableView.itemMaterials[(int)ItemKind.Porro].mainTexture != null &&
                  screen.tableView.itemModels[(int)ItemKind.Porro].GetComponent<MeshFilter>().sharedMesh.vertexCount >= 64 &&
                  screen.tableView.itemModels[(int)ItemKind.Porro].GetComponent<MeshFilter>().sharedMesh.bounds.size.y > .9f,
                  "Cigarrillo suministrado o textura sin asignar");
            var ammoPreview = new MatchState(); ammoPreview.StartMatch();
            ammoPreview.magazine.Clear();
            for (int i = 0; i < 8; i++) ammoPreview.magazine.Add(i < 4 ? Shell.Live : Shell.Blank);
            screen.tableView.ShowLoadPreview(ammoPreview);
            float surface = AulaEnvironment.TableSurfaceHeight(GameObject.Find("Mesa_De_Juego").transform);
            foreach (var shell in screen.tableView.bulletProps)
            {
                Check(shell.gameObject.activeSelf, "Falta una bala durante la carga completa");
                float bottom = float.PositiveInfinity;
                foreach (var renderer in shell.GetComponentsInChildren<Renderer>())
                    if (renderer.enabled) bottom = Mathf.Min(bottom, renderer.bounds.min.y);
                Check(Mathf.Abs(bottom - surface) < .001f, "La bala no está apoyada en el tablero: " + shell.name);
            }
            screen.tableView.HideLoadPreview();
            foreach (var shell in screen.tableView.bulletProps)
                Check(!shell.gameObject.activeSelf, "Las balas siguen visibles durante el turno");
            for (int player = 0; player < 2; player++)
            {
                screen.tableView.SetSeat(player);
                Physics.SyncTransforms();
                CheckRay(screen.tableView.tableCamera, screen.tableView.gun.position+Vector3.up*.04f,
                         WorldHotspot.Role.Gun, "Arma fuera de alcance");
                var ownTarget = UnityEngine.Object.FindObjectsByType<WorldHotspot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var spot in ownTarget)
                    if (spot.role == WorldHotspot.Role.SelfTarget && spot.owner == player)
                        CheckRay(screen.tableView.tableCamera, spot.transform.position + Vector3.up * .02f,
                                 WorldHotspot.Role.SelfTarget, "Marca propia inaccesible");
                CheckRay(screen.tableView.tableCamera, screen.tableView.players[1-player].position+Vector3.up*1.26f,
                         WorldHotspot.Role.Body, "Rival inaccesible");
                CheckRay(screen.tableView.tableCamera, screen.tableView.itemSlots[player * 8].transform.position + Vector3.up * .03f,
                         WorldHotspot.Role.Item, "Objeto propio inaccesible");
                CheckRay(screen.tableView.tableCamera, screen.tableView.itemSlots[player * 8].transform.position+Vector3.up*.07f,
                         WorldHotspot.Role.Item, "Modelo del objeto propio inaccesible");
                CheckRay(screen.tableView.tableCamera, screen.tableView.itemSlots[(1 - player) * 8].transform.position + Vector3.up * .03f,
                         WorldHotspot.Role.Item, "Objeto rival inaccesible");
            }
            Check(screen.audioManager.gameMusic != null && screen.audioManager.gameMusic.name.StartsWith("Piano Black") &&
                  screen.audioManager.endingMusic != null && screen.audioManager.endingMusic.name.StartsWith("Liquid Smooth") &&
                  screen.audioManager.shotLive != null && screen.audioManager.shotLive.length < .8f &&
                  screen.audioManager.shotBlank != null,
                  "Música de partida o sonidos de disparo sin asignar");
            CheckNoMissingScripts(game);
            var menu = EditorSceneManager.OpenScene("Assets/SemestreFinal/Scenes/MainMenu.unity", OpenSceneMode.Single);
            var bridge = UnityEngine.Object.FindFirstObjectByType<MenuConnection>();
            Check(bridge != null && bridge.controller != null && bridge.menuMusic != null, "Conexión del menú incompleta");
            Check(bridge.creditsMusic != null && bridge.creditsMusic.name == "Dystopia" && bridge.creditsMusic != bridge.menuMusic,
                "Falta la pista independiente de créditos");
            var options = new SerializedObject(bridge.controller).FindProperty("options");
            Check(options != null && options.arraySize >= 2, "Opciones del menú perdidas");
            foreach (var label in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Check(label.font != null, "Fuente de menú perdida: " + label.name);
            CheckNoMissingScripts(menu);
            Check(EditorBuildSettings.scenes.Length == 2 && EditorBuildSettings.scenes[0].enabled && EditorBuildSettings.scenes[1].enabled, "Escenas no incluidas en la compilación");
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

            rules=new MatchState();rules.StartMatch();
            rules.magazine.Clear();rules.magazine.AddRange(new[]{Shell.Live,Shell.Blank,Shell.Blank});
            Check(rules.Shoot(false) && rules.awaitingReload && rules.magazine.Count==2 && !rules.CanAct,
                  "La última bala real no inició recarga con fogueo restante");
            Check(!rules.Shoot(true) && rules.magazine.Count==2,"Se pudo disparar fogueo después de agotar las reales");
            rules.LoadMagazine();
            Check(rules.magazine.Contains(Shell.Live) && !rules.awaitingReload,"La recarga no repuso balas reales");
            rules.magazine.Clear();rules.magazine.AddRange(new[]{Shell.Live,Shell.Blank});
            rules.players[rules.currentPlayer].items.Clear();rules.players[rules.currentPlayer].items.Add(ItemKind.Bebida);
            Check(rules.UseItem(rules.currentPlayer,0) && rules.awaitingReload && rules.magazine.Count==1,
                  "Expulsar la última real no inició recarga");
            rules=new MatchState();rules.StartMatch();rules.players[1].health=1;rules.players[0].roundWins=1;
            rules.magazine.Clear();rules.magazine.AddRange(new[]{Shell.Live,Shell.Blank});
            Check(rules.Shoot(false) && rules.MatchOver && !rules.awaitingReload,
                  "La recarga de fogueo se antepuso al final de partida");

            var loads = new MatchState();
            for (int i = 0; i < 600; i++)
            {
                loads.LoadMagazine();
                bool balanced = loads.liveLoaded == loads.blankLoaded && loads.liveLoaded >= 1 && loads.liveLoaded <= 4;
                bool uneven = loads.liveLoaded + loads.blankLoaded == 6 && Mathf.Abs(loads.liveLoaded - loads.blankLoaded) == 2;
                Check(balanced || uneven, "La carga contiene una combinación fuera de rango");
                Check(loads.magazine.FindAll(shell => shell == Shell.Live).Count == loads.liveLoaded &&
                    loads.magazine.FindAll(shell => shell == Shell.Blank).Count == loads.blankLoaded,
                    "La carga anunciada no coincide con las balas del cargador");
            }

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
            ValidateDeterminism();
            Debug.Log("[Lacetania] Validación completa: escenas, referencias, audio, scripts y 100 partidas simuladas.");
        }

        // PvP en red (Docs/PVP.md, paso 1): dos MatchState con la misma semilla y las mismas
        // acciones deben acabar idénticos. No abre escenas ni regenera nada, se puede lanzar sola:
        // Unity -batchmode -projectPath . -executeMethod Lacetania.Editor.ValidatePlayableProject.ValidateDeterminism -quit
        [MenuItem("Lacetania/Validar determinismo de MatchState")]
        public static void ValidateDeterminism()
        {
            const int seeds = 300;
            var openingMagazines = new System.Collections.Generic.HashSet<string>();
            int actions = 0, pills = 0, phones = 0, rematches = 0;
            for (int seed = 0; seed < seeds; seed++)
            {
                // Semillas variadas, incluidas negativas y extremos.
                int s = seed == 0 ? int.MinValue : seed == 1 ? int.MaxValue : seed == 2 ? 0 : seed * -7919 + 13;
                var a = new MatchState(s);
                var b = new MatchState(s);
                Check(a.seed == s && b.seed == s, "La semilla no se conservó");
                // El «jugador» que decide las acciones tiene su propio generador: no comparte
                // estado con las réplicas, igual que en red las acciones llegan desde fuera.
                var driver = new System.Random(s ^ 0x5bd1e995);
                // Tres partidas seguidas sobre las mismas réplicas: la revancha (StartMatch otra
                // vez) también tiene que seguir sincronizada.
                for (int match = 0; match < 3; match++)
                {
                    a.StartMatch(); b.StartMatch();
                    if (match == 0)
                    {
                        var opening = new System.Text.StringBuilder();
                        foreach (var shell in a.magazine) opening.Append(shell == Shell.Live ? 'L' : 'B');
                        openingMagazines.Add(opening.ToString());
                    }
                    else rematches++;
                    Same(a, b, s, "StartMatch");
                    for (int step = 0; step < 800 && !a.MatchOver; step++)
                    {
                        string action;
                        if (a.awaitingNextRound) { a.BeginRound(); b.BeginRound(); action = "BeginRound"; }
                        else if (a.awaitingReload) { a.LoadMagazine(); b.LoadMagazine(); action = "LoadMagazine"; }
                        else if (a.players[a.currentPlayer].items.Count > 0 && driver.NextDouble() < .35)
                        {
                            int owner = a.currentPlayer;
                            int index = driver.Next(a.players[owner].items.Count);
                            var kind = a.players[owner].items[index];
                            bool ra = a.UseItem(owner, index), rb = b.UseItem(owner, index);
                            Check(ra == rb, $"UseItem devolvió distinto (semilla {s}, paso {step})");
                            if (ra && kind == ItemKind.Pildoras) pills++;
                            if (ra && kind == ItemKind.Telefono) phones++;
                            action = $"UseItem({owner},{index}:{kind})";
                        }
                        else
                        {
                            bool atSelf = driver.NextDouble() < .3;
                            Check(a.Shoot(atSelf) == b.Shoot(atSelf), $"Shoot devolvió distinto (semilla {s}, paso {step})");
                            action = $"Shoot({atSelf})";
                        }
                        actions++;
                        Same(a, b, s, action);
                    }
                    Check(a.MatchOver && b.MatchOver, $"Partida determinista sin terminar (semilla {s})");
                }
            }
            // Si la semilla no influyera (p. ej. un Random sin semilla escondido), todas las cargas
            // iniciales serían iguales; con 300 semillas tiene que haber variedad.
            Check(openingMagazines.Count >= 10, $"La semilla apenas cambia la carga inicial ({openingMagazines.Count} variantes)");
            Check(pills > 50 && phones > 50, $"La prueba no ejercitó píldoras/teléfono lo suficiente ({pills}/{phones})");

            // Modo local: cada partida sin semilla explícita recibe una distinta.
            var localSeeds = new System.Collections.Generic.HashSet<int>();
            for (int i = 0; i < 200; i++) localSeeds.Add(new MatchState().seed);
            Check(localSeeds.Count >= 199, "Las partidas locales repiten semilla");

            Debug.Log($"[Lacetania] Determinismo OK: {seeds} semillas, {seeds * 3} partidas ({rematches} revanchas), " +
                      $"{actions} acciones replicadas, {pills} píldoras y {phones} teléfonos, " +
                      $"{openingMagazines.Count} cargas iniciales distintas.");
        }

        private static void Same(MatchState a, MatchState b, int seed, string action)
        {
            string fa = a.Fingerprint(), fb = b.Fingerprint();
            Check(fa == fb, $"Réplicas desincronizadas (semilla {seed}) tras {action}:\n  A: {fa}\n  B: {fb}");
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
