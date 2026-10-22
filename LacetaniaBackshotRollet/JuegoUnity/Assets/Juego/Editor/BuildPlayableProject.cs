using System;
using System.IO;
using Lacetania.Roulette;
using SemestreFinal.Menu;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Lacetania.Editor
{
    public static class BuildPlayableProject
    {
        private const string Root = "Assets/Juego";

        [MenuItem("Lacetania/Generar juego jugable")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            BuildCigarettePrefab();
            CreateShotCue();
            ConfigurePipeline();
            BuildTableScene();
            ConnectMenu();
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/SemestreFinal/Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene("Assets/SemestreFinal/Scenes/AulaProfesores.unity", true), // Llegada antes de la partida.
                new EditorBuildSettingsScene("Assets/Juego/Scenes/Juego.unity", true)
            };
            AssetDatabase.SaveAssets();
            Debug.Log("[Lacetania] Menú y juego listos. Escenas añadidas a Build Settings.");
        }

        private static void ConfigurePipeline()
        {
            const string rendererPath = Root + "/Materials/JuegoRenderer.asset";
            const string pipelinePath = Root + "/Materials/JuegoURP.asset";
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, rendererPath);
            }
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, pipelinePath);
            }
            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
        }

        private static void ConnectMenu()
        {
            var scene = EditorSceneManager.OpenScene("Assets/SemestreFinal/Scenes/MainMenu.unity", OpenSceneMode.Single);
            var controller = UnityEngine.Object.FindFirstObjectByType<MenuController>();
            if (controller == null) throw new Exception("El menú suministrado no contiene MenuController.");
            var bridge = controller.gameObject.GetComponent<MenuConnection>();
            if (bridge == null) bridge = controller.gameObject.AddComponent<MenuConnection>();
            bridge.controller = controller;
            bridge.menuMusic = FindClip("End of the Road");
            // El menú v10 ya coloca la pizarra y su cámara lejos del pilar A: se usa su destino tal cual.
            var settingsView = GameObject.Find("Destino_Pizarra");
            if (settingsView == null) throw new Exception("Falta el destino de cámara de ajustes.");
            var board = GameObject.Find("Pizarra_Tablero");
            if (board == null) throw new Exception("Falta la pizarra de ajustes.");
            var settingsLamp = GameObject.Find("Luz_pizarra_ajustes");
            if (settingsLamp == null) settingsLamp = new GameObject("Luz_pizarra_ajustes");
            // A medio camino entre la cámara y la pizarra, algo por encima (como antes, pero siguiendo a la pizarra).
            settingsLamp.transform.position = Vector3.Lerp(board.transform.position, settingsView.transform.position, .5f) + Vector3.up * .4f;
            var boardLight = settingsLamp.GetComponent<Light>();
            if (boardLight == null) boardLight = settingsLamp.AddComponent<Light>();
            boardLight.type = LightType.Point;
            boardLight.range = 3f;
            boardLight.intensity = 1.4f;
            boardLight.shadows = LightShadows.None;
            var serializedController = new SerializedObject(controller);
            serializedController.FindProperty("confirmClip").objectReferenceValue = FindClip("button01");
            serializedController.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void BuildTableScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.22f, .225f, .21f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(.035f, .026f, .026f);
            RenderSettings.fogDensity = .025f;

            Material wood = GrungyTableMaterial();
            Material metal = Mat("Laton", new Color(.37f, .27f, .16f));
            Material black = Mat("Pared", new Color(.035f, .035f, .035f));
            Material floor = Mat("Suelo", new Color(.065f, .06f, .06f));
            Material tray = Mat("FichaOscura", new Color(.14f, .13f, .11f));
            Material chalk = Mat("Tiza", new Color(.71f, .65f, .51f));
            Material red = Mat("Rojo", new Color(.26f, .075f, .07f));
            Material blue = Mat("Azul", new Color(.07f, .13f, .16f));
            Material skin = Mat("PielProvisional", new Color(.39f, .31f, .26f));

            Cube("Suelo", new Vector3(0, -.09f, 0), new Vector3(18, .16f, 18), floor);
            Cube("Pared_trasera", new Vector3(0, 2.5f, 5), new Vector3(18, 5.1f, .12f), black);
            Cube("Pared_delantera", new Vector3(0, 2.5f, -5), new Vector3(18, 5.1f, .12f), black);
            Cube("Pared_izquierda", new Vector3(-6, 2.5f, 0), new Vector3(.12f, 5.1f, 12), black);
            Cube("Pared_derecha", new Vector3(6, 2.5f, 0), new Vector3(.12f, 5.1f, 12), black);
            Cube("Mesa_tablero", new Vector3(0, .68f, 0), new Vector3(4.1f, .16f, 3.45f), wood);
            Cube("Mesa_borde_delante", new Vector3(0, .64f, -1.74f), new Vector3(4.25f, .12f, .08f), metal);
            Cube("Mesa_borde_detras", new Vector3(0, .64f, 1.74f), new Vector3(4.25f, .12f, .08f), metal);
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    Cube("Pata_mesa", new Vector3(x * 1.78f, .3f, z * 1.4f), new Vector3(.13f, .6f, .13f), metal);
            // Líneas físicas pintadas sobre la mesa, como zonas de juego.
            Cube("Linea_centro", new Vector3(0, .764f, 0), new Vector3(3.4f, .003f, .012f), chalk);
            for (int i = 0; i < 64; i++)
            {
                float a = i * Mathf.PI * 2f / 64f;
                float r = 1.0f;
                var tick = Cube("Circulo_tiza", new Vector3(Mathf.Sin(a) * r, .766f, Mathf.Cos(a) * r),
                                new Vector3(.010f, .002f, .11f), chalk);
                tick.transform.rotation = Quaternion.Euler(0, i * 360f / 64f, 0);
            }
            for (int x = -1; x <= 1; x += 2)
                Cube("Linea_lateral", new Vector3(x * 1.78f, .764f, 0), new Vector3(.012f, .003f, 3.1f), chalk);

            var camObj = new GameObject("Camara_mesa"); camObj.tag = "MainCamera";
            var cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = 64; cam.nearClipPlane = .05f; cam.farClipPlane = 40;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.025f, .02f, .02f);
            camObj.AddComponent<AudioListener>();
            var seats = new Transform[2];
            seats[0] = new GameObject("Vista_jugador_1").transform;
            seats[0].position = new Vector3(0, 2.35f, -2.85f);
            seats[0].LookAt(new Vector3(0, .82f, .28f));
            seats[1] = new GameObject("Vista_jugador_2").transform;
            seats[1].position = new Vector3(0, 2.35f, 2.85f);
            seats[1].LookAt(new Vector3(0, .82f, -.28f));
            camObj.transform.SetPositionAndRotation(seats[0].position, seats[0].rotation);
            var cameraRig = camObj.AddComponent<TableCameraRig>();
            cameraRig.sceneCamera = cam;
            cameraRig.seats = seats;
            var selfHitOverlay = camObj.AddComponent<SelfHitOverlay>();

            var figures = new Transform[2];
            figures[0] = FigureFromModel("Jugador_1_Hinata", new Vector3(0, -.25f, -1.48f),
                                         FindModel("Hinata_Game.obj"), 2.10f, 0f,
                                         new[] { TexturedMat("Hinata_PielYRopa", "Hinata_BaseColor.jpg", Color.white) },
                                         Vector3.one);
            // The supplied tank now rests on the room floor. The tabletop may
            // naturally hide its lower tracks rather than a raised wooden slab.
            figures[1] = FigureFromModel("Jugador_2_T34", new Vector3(0, 0f, 2.35f),
                                         FindModel("T34_85_low.fbx"), 2.48f, 90f,
                                         TankMaterials(), new Vector3(.84f, 1.60f, 1.20f));
            var ownArmsModel = FindModel("Hinata_Brazos.obj");
            if (ownArmsModel == null) throw new Exception("Falta la malla de los brazos de Hinata");
            var ownArms = (GameObject)PrefabUtility.InstantiatePrefab(ownArmsModel);
            ownArms.name = "Brazos_propios_J1";
            var fullHinata = figures[0].GetChild(0);
            // Lift the camera-only copy slightly above the table so both
            // forearms remain visible instead of being clipped by its top.
            ownArms.transform.SetPositionAndRotation(fullHinata.position + new Vector3(0, .09f, .07f), fullHinata.rotation);
            ownArms.transform.localScale = fullHinata.lossyScale;
            foreach (var collider in ownArms.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(collider);
            var forearmSkin = Mat("Hinata_AntebrazosJ1", new Color(.67f, .48f, .38f));
            forearmSkin.shader = Shader.Find("Universal Render Pipeline/Unlit");
            forearmSkin.SetColor("_BaseColor", new Color(.67f, .48f, .38f));
            EditorUtility.SetDirty(forearmSkin);
            foreach (var renderer in ownArms.GetComponentsInChildren<Renderer>(true))
            {
                renderer.sharedMaterial = forearmSkin;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            for (int side = -1; side <= 1; side += 2)
            {
                // Smooth camera-only forearm joins the real hand mesh to the
                // lower frame; no collider can steal clicks from the table.
                var forearm = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                forearm.name = side < 0 ? "Antebrazo_J1_izquierdo" : "Antebrazo_J1_derecho";
                forearm.transform.position = new Vector3(side * .46f, .845f, -1.57f);
                forearm.transform.rotation = Quaternion.Euler(90f, 0, side * -4f);
                forearm.transform.localScale = new Vector3(.085f, .83f, .085f);
                forearm.transform.SetParent(ownArms.transform, true);
                forearm.GetComponent<Renderer>().sharedMaterial = forearmSkin;
                UnityEngine.Object.DestroyImmediate(forearm.GetComponent<Collider>());
            }
            ownArms.SetActive(false);
            var electric = Mat("DescargaCian", new Color(.28f, .88f, 1f));
            electric.EnableKeyword("_EMISSION");
            electric.SetColor("_EmissionColor", new Color(.45f, 2.0f, 3.0f));
            for (int p = 0; p < figures.Length; p++)
            {
                var hit = figures[p].gameObject.AddComponent<PlayerHitEffect>();
                hit.sparkMaterial = electric;
                hit.isVehicle = p == 1;
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Cube("Aparato_de_mesa", new Vector3(side * 2.35f, .90f, 2.05f), new Vector3(.55f, .60f, .32f), black);
                var dial = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                dial.name = "Dial_del_aparato";
                dial.transform.position = new Vector3(side * 2.35f, .94f, 1.87f);
                dial.transform.rotation = Quaternion.Euler(90, 0, 0);
                dial.transform.localScale = new Vector3(.23f, .03f, .23f);
                dial.GetComponent<Renderer>().sharedMaterial = metal;
            }
            for (int p = 0; p < 2; p++)
            {
                var spot = figures[p].gameObject.AddComponent<WorldHotspot>();
                spot.role = WorldHotspot.Role.Body; spot.owner = p;
            }
            for (int p = 0; p < 2; p++)
            {
                float z = p == 0 ? -1.47f : 1.47f;
                var root = new GameObject("Marca_TU_J" + (p + 1)).transform;
                root.position = new Vector3(0, .785f, z);
                var target = Cube("Zona_clicable", root.position, new Vector3(.57f, .018f, .28f), black);
                target.transform.SetParent(root, true);
                var spot = root.gameObject.AddComponent<WorldHotspot>();
                spot.role = WorldHotspot.Role.SelfTarget; spot.owner = p;
                var markA = Cube("Marca_cruz_A", root.position + new Vector3(0, .024f, 0), new Vector3(.30f, .012f, .035f), chalk);
                markA.transform.SetParent(root, true);
                var markB = Cube("Marca_cruz_B", root.position + new Vector3(0, .024f, 0), new Vector3(.035f, .012f, .19f), chalk);
                markB.transform.SetParent(root, true);
            }

            var gun = new GameObject("Arma_animada").transform;
            gun.position = new Vector3(0, .81f, 0);
            gun.rotation = Quaternion.Euler(0, 13, 0);
            var gunHit = gun.gameObject.AddComponent<BoxCollider>();
            gunHit.center = new Vector3(0, .11f, 0); gunHit.size = new Vector3(.75f, .25f, .6f);
            var gunSpot = gun.gameObject.AddComponent<WorldHotspot>(); gunSpot.role = WorldHotspot.Role.Gun;
            var gunVisual = new GameObject("Soporte_modelo_pistola").transform;
            gunVisual.SetParent(gun, false);
            gunVisual.localPosition = new Vector3(0, .22f, 0);
            var gunPrefab = FindModel("model.fbx");
            if (gunPrefab != null)
            {
                var instance = Fit(gunPrefab, gunVisual, 1.08f, false, true);
                instance.name = "Pistola_proporcionada";
                foreach (var importedCamera in instance.GetComponentsInChildren<Camera>(true)) importedCamera.enabled = false;
                var gunRenderers = instance.GetComponentsInChildren<Renderer>();
                Bounds assembled = gunRenderers[0].bounds;
                foreach (var renderer in gunRenderers) if (renderer.enabled) assembled.Encapsulate(renderer.bounds);
                instance.transform.position += gunVisual.position - assembled.center;
                var finish = TexturedMat("ArmaTexturizada", "Luger_Luger_BaseColor.png", new Color(.72f, .72f, .72f));
                finish.SetFloat("_Metallic", .30f);
                finish.SetFloat("_Smoothness", .30f);
                foreach (var renderer in instance.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = finish;
            }
            else
            {
                // Solo se usa si desaparece el modelo suministrado.
                Material gunMetal = Mat("ArmaMetalOscuro", new Color(.08f, .085f, .08f));
                Primitive("Cañón_provisional", PrimitiveType.Cylinder, gun,
                          new Vector3(0, .12f, .29f), new Vector3(.055f, .46f, .055f), gunMetal);
                Primitive("Cámara_provisional", PrimitiveType.Cube, gun,
                          new Vector3(0, .08f, -.23f), new Vector3(.22f, .17f, .38f), gunMetal);
                Primitive("Empuñadura_provisional", PrimitiveType.Cube, gun,
                          new Vector3(0, .0f, -.46f), new Vector3(.18f, .12f, .22f), wood);
            }
            // El destello sigue la boca del arma, también cuando el modelo gira al apuntar.
            var flashObj = new GameObject("Fogonazo");
            flashObj.transform.SetParent(gunPrefab != null ? gunVisual : gun, false);
            flashObj.transform.localPosition = new Vector3(0, gunPrefab != null ? .26f : .12f,
                                                           gunPrefab != null ? .62f : .77f);
            var flashMaterial = Mat("Fogonazo", new Color(1f, .62f, .20f));
            flashMaterial.EnableKeyword("_EMISSION");
            flashMaterial.SetColor("_EmissionColor", new Color(3.5f, 1.5f, .3f));
            var flashCore = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flashCore.name = "Núcleo_luminoso"; flashCore.transform.SetParent(flashObj.transform, false);
            flashCore.transform.localPosition = new Vector3(0, 0, .045f);
            flashCore.transform.localScale = new Vector3(.085f, .085f, .14f);
            flashCore.GetComponent<Collider>().enabled = false;
            flashCore.GetComponent<Renderer>().sharedMaterial = flashMaterial;
            for (int spike = 0; spike < 4; spike++)
            {
                float angle = spike * Mathf.PI * .5f;
                var ray = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ray.name = "Chispa_del_cañón";
                ray.transform.SetParent(flashObj.transform, false);
                ray.transform.localPosition = new Vector3(Mathf.Cos(angle) * .045f,
                                                           Mathf.Sin(angle) * .045f, .11f);
                ray.transform.localRotation = Quaternion.Euler(-Mathf.Sin(angle) * 20f,
                                                                 Mathf.Cos(angle) * 20f, 0);
                ray.transform.localScale = new Vector3(.015f, .015f, .18f);
                ray.GetComponent<Collider>().enabled = false;
                ray.GetComponent<Renderer>().sharedMaterial = flashMaterial;
            }
            var flashLight = flashObj.AddComponent<Light>(); flashLight.type = LightType.Point;
            flashLight.range = .60f; flashLight.intensity = 1.8f;
            flashLight.color = new Color(1f, .60f, .25f);
            flashLight.shadows = LightShadows.None;
            flashObj.SetActive(false);

            var rounds = new Transform[8];
            var bulletPrefab = FindModel("9mm.fbx");
            for (int i = 0; i < rounds.Length; i++)
            {
                var anchor = new GameObject("Bala_visible_" + (i + 1)).transform;
                anchor.position = new Vector3(-.7f + i * .2f, .80f, .36f);
                if (bulletPrefab != null) Fit(bulletPrefab, anchor, .18f, true);
                else
                {
                    var round = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    round.transform.SetParent(anchor, false);
                    round.transform.localScale = new Vector3(.02f, .05f, .02f);
                    round.GetComponent<Renderer>().sharedMaterial = metal;
                }
                rounds[i] = anchor;
            }

            var slots = new WorldHotspot[16];
            for (int p = 0; p < 2; p++)
                for (int i = 0; i < 8; i++)
                {
                    float z = p == 0 ? -1.03f : 1.03f;
                    var root = new GameObject($"Objeto_J{p + 1}_{i + 1}").transform;
                    root.position = new Vector3(-1.5f + i * .43f, .79f, z);
                    var card = Cube("Ficha_clicable", root.position + Vector3.up * .12f,
                                    new Vector3(.40f, .30f, .52f), tray);
                    card.transform.SetParent(root, true);
                    card.GetComponent<Renderer>().enabled = false;
                    var spot = root.gameObject.AddComponent<WorldHotspot>();
                    spot.role = WorldHotspot.Role.Item; spot.owner = p; spot.index = i;
                    spot.modelAnchor = new GameObject("Modelo_objeto").transform;
                    spot.modelAnchor.SetParent(root, false);
                    spot.modelAnchor.localPosition = new Vector3(0, .05f, p == 0 ? .12f : -.12f);
                    slots[p * 8 + i] = spot;
                }

            // Vidas físicas en ambos laterales: la cámara puede acercarse a ellas tras cada daño.
            var lifeTokens = new Transform[12];
            var lifeBars = new Transform[2];
            Material inactiveLife = Mat("VidaApagada", new Color(.055f, .055f, .05f));
            Material[] activeLife = { Mat("VidaJugador1", new Color(.36f, .70f, .86f)),
                                      Mat("VidaJugador2", new Color(.92f, .47f, .27f)) };
            for (int p = 0; p < 2; p++)
            {
                float x = p == 0 ? -1.94f : 1.94f;
                var bar = new GameObject("Vidas_J" + (p + 1)).transform;
                bar.position = new Vector3(x, .80f, 0);
                lifeBars[p] = bar;
                Primitive("Soporte_vidas", PrimitiveType.Cube, bar, Vector3.zero,
                          new Vector3(.19f, .055f, 1.53f), metal);
                for (int i = 0; i < 6; i++)
                {
                    Vector3 place = new Vector3(0, .055f, -.58f + i * .232f);
                    Primitive("Casilla_vida", PrimitiveType.Cylinder, bar, place,
                              new Vector3(.087f, .012f, .087f), inactiveLife);
                    var life = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    life.name = "Vida_" + (i + 1);
                    life.transform.SetParent(bar, false);
                    life.transform.localPosition = place + Vector3.up * .027f;
                    life.transform.localScale = new Vector3(.09f, .032f, .09f);
                    life.GetComponent<Renderer>().sharedMaterial = activeLife[p];
                    lifeTokens[p * 6 + i] = life.transform;
                }
            }

            var lightObj = new GameObject("Lámpara_sobre_mesa");
            lightObj.transform.position = new Vector3(0, 3.7f, -.3f);
            lightObj.transform.LookAt(new Vector3(0, .70f, 0));
            var light = lightObj.AddComponent<Light>(); light.type = LightType.Spot;
            light.range = 9; light.spotAngle = 78; light.intensity = 5.2f;
            light.color = new Color(1, .90f, .78f);
            Cube("Lámpara_carcasa", new Vector3(0, 3.67f, -.3f), new Vector3(1.3f, .13f, .35f), black);
            for (int i = -1; i <= 1; i += 2)
            {
                var side = new GameObject("Luz_roja_ambiente");
                side.transform.position = new Vector3(i * 3.6f, 2.2f, 0);
                var point = side.AddComponent<Light>(); point.type = LightType.Point;
                point.range = 5; point.intensity = .42f; point.color = new Color(1, .20f, .12f);
            }
            for (int p = 0; p < 2; p++)
            {
                float sign = p == 0 ? -1 : 1;
                var key = new GameObject("Luz_de_personaje_" + (p + 1));
                key.transform.position = new Vector3(sign * 1.7f, 2.5f, sign * 1.0f);
                key.transform.LookAt(new Vector3(0, 1.25f, p == 0 ? -1.48f : 2.35f));
                var spot = key.AddComponent<Light>(); spot.type = LightType.Spot;
                spot.range = 5; spot.spotAngle = 70; spot.intensity = 1.6f;
                spot.color = p == 0 ? new Color(.62f, .76f, .83f) : new Color(1, .55f, .39f);
                var objectsLight = new GameObject("Luz_de_objetos_" + (p + 1));
                objectsLight.transform.position = new Vector3(0, 1.65f, sign * 1.3f);
                var point = objectsLight.AddComponent<Light>(); point.type = LightType.Point;
                point.range = 3.4f; point.intensity = 1.2f;
                point.color = new Color(1, .94f, .83f);
            }
            var fill = new GameObject("Luz_de_relleno_frontal");
            fill.transform.position = new Vector3(0, 2.65f, -2.15f);
            fill.transform.LookAt(new Vector3(0, .9f, 0));
            var fillSpot = fill.AddComponent<Light>(); fillSpot.type = LightType.Spot;
            fillSpot.range = 6f; fillSpot.spotAngle = 95f; fillSpot.intensity = 1.35f;
            fillSpot.color = new Color(.73f, .84f, 1f);
            var tankLight = new GameObject("Luz_del_tanque");
            tankLight.transform.position = new Vector3(-.7f, 2.65f, 1.65f);
            tankLight.transform.LookAt(new Vector3(0, 1.05f, 2.35f));
            var tankSpot = tankLight.AddComponent<Light>();
            tankSpot.type = LightType.Spot;
            tankSpot.range = 4.2f; tankSpot.spotAngle = 55f; tankSpot.intensity = 2.15f;
            tankSpot.color = new Color(.80f, .89f, 1f);
            tankSpot.shadows = LightShadows.None;
            var tankFill = new GameObject("Relleno_del_tanque");
            tankFill.transform.position = new Vector3(0, 2.00f, 2.55f);
            var tankPoint = tankFill.AddComponent<Light>();
            tankPoint.type = LightType.Point; tankPoint.range = 1.9f; tankPoint.intensity = 2.2f;
            tankPoint.color = new Color(.85f, .90f, 1f); tankPoint.shadows = LightShadows.None;

            var systems = new GameObject("Sistemas");
            var audio = systems.AddComponent<GameAudio>();
            audio.gameMusic = FindClip("Piano Black");
            audio.alternateGameMusic = FindClip("Blade x Into The Void");
            audio.shotLive = FindClip("DisparoRealCorto");
            audio.shotBlank = FindClip("Disparo Falso"); audio.click = FindClip("button01");
            audio.item = FindClip("Clic03"); audio.reload = FindClip("button04"); audio.hurt = FindClip("Latidos");
            var view = systems.AddComponent<TableView>();
            view.gun = gun; view.gunModel = gunPrefab != null ? gunVisual : null;
            view.players = figures; view.firstPersonArms = ownArms.transform; view.muzzleFlash = flashObj.transform;
            view.flashLight = flashLight; view.bulletProps = rounds; view.tableCamera = cam;
            view.selfHitOverlay = selfHitOverlay;
            view.liveShellMaterial = TexturedMat("BalaRealRoja", "Bullet_9mm_low_DefaultMaterial_BaseColor.png", new Color(.98f, .28f, .20f));
            view.blankShellMaterial = TexturedMat("BalaFogueoAzul", "Bullet_9mm_low_DefaultMaterial_BaseColor.png", new Color(.22f, .55f, 1f));
            view.liveShellMaterial.SetFloat("_Metallic", .36f);
            view.blankShellMaterial.SetFloat("_Metallic", .36f);
            view.seats = seats; view.itemSlots = slots; view.cameraRig = cameraRig;
            view.lifeTokens = lifeTokens; view.lifeBars = lifeBars;
            view.itemModels = new[] { FindModel("syringe.fbx"), FindModel("White Monster color mm.obj"), FindModel("Handcuffs.obj"),
                                      FindModel("lupa-sketchfab.fbx"), FindModel("pillbottle.fbx"), FindModel("CP.obj"),
                                      AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Cigarrillo.prefab") };
            view.itemMaterials = new[]
            {
                TexturedMat("Objeto_Adrenalina", "syringeColor.png", Color.white),
                TexturedMat("Objeto_Bebida", "White Monster color mm_1.jpeg", Color.white),
                TexturedMat("Objeto_Esposas", "gltf_embedded_0.png", Color.white),
                Mat("Objeto_Lupa", new Color(.16f, .17f, .17f)),
                TexturedMat("Objeto_Pildoras", "pillbottle_pillbottle_BaseColor.png", Color.white),
                TexturedMat("Objeto_Telefono", "CP_DiffuseColor.png", Color.white),
                TexturedMat("Objeto_Cigarrillo", "baking_1.png", Color.white)
            };
            view.pillsCapMaterial = TexturedMat("PildorasTapa", "pillbottle_pillbottlecap_BaseColor.png", Color.white);
            view.pillsLabelMaterial = TexturedMat("PildorasEtiqueta", "pillbottlelabelunwarplabel.png", Color.white);
            view.pillMaterial = Mat("PildorasSueltas", new Color(.86f, .48f, .31f));
            view.phoneButtonMaterial = Mat("TelefonoBoton", new Color(.21f, .24f, .29f));
            view.magnifierMetalMaterial = Mat("LupaMetal", new Color(.61f, .49f, .28f));
            view.magnifierLensMaterial = Mat("LupaLente", new Color(.58f, .73f, .77f));
            view.jointFilterMaterial = Mat("PorroBoquilla", new Color(.50f, .32f, .17f));
            view.jointBandMaterial = Mat("PorroBanda", new Color(.26f, .28f, .13f));
            view.jointTipMaterial = Mat("PorroPunta", new Color(.13f, .25f, .10f));
            var screen = systems.AddComponent<GameScreen>(); screen.audioManager = audio; screen.tableView = view;
            EditorSceneManager.SaveScene(scene, Root + "/Scenes/Juego.unity");
        }

        private static void CreateShotCue()
        {
            // El archivo original tiene dos golpes. El segundo es el disparo contundente;
            // se extrae como WAV corto para que no vuelva a sonar durante la descarga.
            var original = FindClip("Disparo Real");
            if (original == null) throw new Exception("Falta el sonido de disparo suministrado.");
            original.LoadAudioData();
            var source = new float[original.samples * original.channels];
            if (!original.GetData(source, 0)) throw new Exception("No se pudo leer el sonido de disparo.");
            int startFrame = Mathf.RoundToInt(.60f * original.frequency);
            int frameCount = Mathf.RoundToInt(.53f * original.frequency);
            int channels = original.channels;
            int bytes = frameCount * channels * 2;
            string path = Root + "/Audio/Sfx/Sonido de disparo/Real/DisparoRealCorto.wav";
            using (var writer = new BinaryWriter(File.Create(path)))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + bytes);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)channels);
                writer.Write(original.frequency);
                writer.Write(original.frequency * channels * 2);
                writer.Write((short)(channels * 2));
                writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                writer.Write(bytes);
                for (int frame = 0; frame < frameCount; frame++)
                {
                    float fadeIn = Mathf.Clamp01(frame / (original.frequency * .008f));
                    float fadeOut = Mathf.Clamp01((frameCount - frame) / (original.frequency * .12f));
                    float envelope = Mathf.Min(fadeIn, fadeOut);
                    for (int channel = 0; channel < channels; channel++)
                    {
                        float sample = source[(startFrame + frame) * channels + channel] * envelope;
                        writer.Write((short)Mathf.RoundToInt(Mathf.Clamp(sample, -1f, 1f) * 32767f));
                    }
                }
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }

        private static Material TexturedMat(string name, string textureFile, Color tint)
        {
            var mat = Mat(name, tint);
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Models" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!Path.GetFileName(path).Equals(textureFile, StringComparison.OrdinalIgnoreCase)) continue;
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", texture);
                else if (mat.HasProperty("_MainTex")) mat.mainTexture = texture;
                EditorUtility.SetDirty(mat);
                break;
            }
            return mat;
        }

        private static Material JointPaperMaterial()
        {
            const string path = Root + "/Textures/PapelPorro.png";
            const int size = 256;
            var paper = new Texture2D(size, size, TextureFormat.RGB24, true);
            var random = new System.Random(7294);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float fiber = Mathf.PerlinNoise(x * .10f, y * .025f);
                float grain = (float)random.NextDouble();
                float value = Mathf.Clamp01(.78f + (fiber - .5f) * .14f + (grain - .5f) * .055f);
                paper.SetPixel(x, y, new Color(value, value * .94f, value * .79f));
            }
            paper.Apply();
            File.WriteAllBytes(path, paper.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(paper);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var material = Mat("PapelPorro", Color.white);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
            else material.mainTexture = texture;
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", .04f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material GrungyTableMaterial()
        {
            const string path = Root + "/Textures/MesaDesgastada.png";
            const int size = 512;
            var generated = new Texture2D(size, size, TextureFormat.RGB24, false);
            var random = new System.Random(1129);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float grain = Mathf.PerlinNoise(x * .038f, y * .038f);
                    float finer = Mathf.PerlinNoise(x * .32f, y * .32f);
                    float wear = (float)random.NextDouble();
                    float value = .18f + (grain - .5f) * .09f + (finer - .5f) * .035f;
                    Color color = wear > .995f ? new Color(.34f, .28f, .21f) :
                                  new Color(value * .76f, value, value * .64f);
                    generated.SetPixel(x, y, color);
                }
            generated.Apply();
            File.WriteAllBytes(path, generated.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(generated);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var mat = Mat("MesaOscura", Color.white);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", texture);
            else mat.mainTexture = texture;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material[] TankMaterials()
        {
            string[] parts = { "Detalles", "Modulos", "T34" };
            var result = new Material[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                string prefix = "T34_85_low_T_" + parts[i] + ".001_";
                var material = TexturedMat("Tanque_" + parts[i], prefix + "BaseColor.jpeg", Color.white);
                material.SetFloat("_Metallic", .30f);
                material.SetFloat("_Smoothness", .25f);
                foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Models/Personajes/T34" }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!Path.GetFileName(path).Equals(prefix + "Normal.jpeg", StringComparison.OrdinalIgnoreCase)) continue;
                    if (AssetImporter.GetAtPath(path) is TextureImporter importer && importer.textureType != TextureImporterType.NormalMap)
                    {
                        importer.textureType = TextureImporterType.NormalMap;
                        importer.SaveAndReimport();
                    }
                    material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
                    material.EnableKeyword("_NORMALMAP");
                    break;
                }
                EditorUtility.SetDirty(material);
                result[i] = material;
            }
            return result;
        }

        private static Transform FigureFromModel(string name, Vector3 at, GameObject model,
                                                 float largestDimension, float yaw, Material[] materials,
                                                 Vector3 shape)
        {
            if (model == null) throw new Exception("Falta el modelo suministrado para " + name);
            var root = new GameObject(name).transform;
            root.position = at;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.transform.SetParent(root, false);
            instance.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            foreach (var camera in instance.GetComponentsInChildren<Camera>(true)) camera.enabled = false;
            foreach (var light in instance.GetComponentsInChildren<Light>(true)) light.enabled = false;
            foreach (var collider in instance.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(collider);
            var renderers = instance.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) throw new Exception("El modelo " + name + " no tiene mallas visibles");
            Bounds bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            instance.transform.localScale *= largestDimension / Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            instance.transform.localScale = Vector3.Scale(instance.transform.localScale, shape);
            bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            instance.transform.position += new Vector3(at.x - bounds.center.x, at.y + .035f - bounds.min.y,
                                                        at.z - bounds.center.z);
            foreach (var renderer in renderers)
            {
                var assigned = renderer.sharedMaterials;
                for (int i = 0; i < assigned.Length; i++) assigned[i] = materials[Mathf.Min(i, materials.Length - 1)];
                renderer.sharedMaterials = assigned;
                renderer.shadowCastingMode = name.Contains("T34") ? ShadowCastingMode.Off : ShadowCastingMode.On;
            }
            var hit = root.gameObject.AddComponent<BoxCollider>();
            hit.center = name.Contains("T34") ? new Vector3(0, .80f, 0) : new Vector3(0, 1.10f, -.10f);
            hit.size = name.Contains("T34") ? new Vector3(1.45f, 1.60f, 1.84f) : new Vector3(.92f, 2.25f, .45f);
            if (name.Contains("Hinata")) root.gameObject.AddComponent<HinataIdleAnimation>().visual = instance.transform;
            return root;
        }

        private static void BuildCigarettePrefab()
        {
            var source = FindModel("FINALLY.fbx");
            if (source == null) throw new Exception("Falta el FBX de la caja de cigarrillos suministrada");
            if (source.GetComponentInChildren<MeshFilter>()?.sharedMesh == null)
                throw new Exception("FBX de cigarrillos sin malla");
            // El cigarrillo del FBX está hecho de islas abiertas; visto de lado
            // desaparece. Se rehace cerrado y se conservan las zonas UV del atlas
            // original: papel, filtro y extremos.
            const int sides = 16;
            var selectedVertices = new System.Collections.Generic.List<Vector3>();
            var selectedUv = new System.Collections.Generic.List<Vector2>();
            var selectedTriangles = new System.Collections.Generic.List<int>();
            void Wall(float lowY, float highY, float lowV, float highV)
            {
                int start = selectedVertices.Count;
                for (int ring = 0; ring < 2; ring++)
                for (int j = 0; j <= sides; j++)
                {
                    float angle = j * Mathf.PI * 2f / sides;
                    selectedVertices.Add(new Vector3(Mathf.Cos(angle) * .052f,
                                                      ring == 0 ? lowY : highY,
                                                      Mathf.Sin(angle) * .052f));
                    selectedUv.Add(new Vector2(Mathf.Lerp(.654f, .678f, j / (float)sides),
                                               ring == 0 ? lowV : highV));
                }
                for (int j = 0; j < sides; j++)
                {
                    int a = start + j, b = start + sides + 1 + j;
                    selectedTriangles.Add(a); selectedTriangles.Add(b); selectedTriangles.Add(a + 1);
                    selectedTriangles.Add(b); selectedTriangles.Add(b + 1); selectedTriangles.Add(a + 1);
                }
            }
            void Cap(float y, Vector2 uvCenter, bool top)
            {
                int middle = selectedVertices.Count;
                selectedVertices.Add(new Vector3(0, y, 0)); selectedUv.Add(uvCenter);
                for (int j = 0; j < sides; j++)
                {
                    float angle = j * Mathf.PI * 2f / sides;
                    float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
                    selectedVertices.Add(new Vector3(c * .052f, y, s * .052f));
                    selectedUv.Add(uvCenter + new Vector2(c * .010f, s * .010f));
                }
                for (int j = 0; j < sides; j++)
                {
                    selectedTriangles.Add(middle);
                    selectedTriangles.Add(middle + 1 + (top ? (j + 1) % sides : j));
                    selectedTriangles.Add(middle + 1 + (top ? j : (j + 1) % sides));
                }
            }
            Wall(-.5f, .19f, .980f, .895f);
            Wall(.19f, .5f, .862f, .836f);
            Cap(-.5f, new Vector2(.661f, .953f), false);
            Cap(.5f, new Vector2(.553f, .240f), true);
            const string meshPath = Root + "/Models/Objetos/CheapCigarBox/Cigarrillo.asset";
            AssetDatabase.DeleteAsset(meshPath);
            var mesh = new Mesh { name = "Cigarrillo_reparado_desde_FINALLY" };
            mesh.SetVertices(selectedVertices);
            mesh.SetUVs(0, selectedUv);
            mesh.SetTriangles(selectedTriangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, meshPath);
            var prefabRoot = new GameObject("Cigarrillo");
            prefabRoot.AddComponent<MeshFilter>().sharedMesh = mesh;
            var material = TexturedMat("Objeto_Cigarrillo", "baking_1.png", Color.white);
            material.SetFloat("_Surface", 0f);
            material.SetFloat("_AlphaClip", 0f);
            material.SetFloat("_Cull", 2f);
            material.renderQueue = -1;
            EditorUtility.SetDirty(material);
            prefabRoot.AddComponent<MeshRenderer>().sharedMaterial = material;
            PrefabUtility.SaveAsPrefabAsset(prefabRoot, Root + "/Prefabs/Cigarrillo.prefab");
            UnityEngine.Object.DestroyImmediate(prefabRoot);
        }

        private static Transform Figure(string name, Vector3 at, Material clothes, Material skin)
        {
            var root = new GameObject(name).transform; root.position = at;
            Capsule("Cuerpo", root, new Vector3(0, .6f, 0), new Vector3(.55f, .72f, .35f), clothes);
            Sphere("Cabeza", root, new Vector3(0, 1.54f, 0), new Vector3(.34f, .39f, .33f), skin);
            Capsule("BrazoIzquierdo", root, new Vector3(-.4f, .74f, -.2f), new Vector3(.18f, .48f, .17f), clothes);
            Capsule("BrazoDerecho", root, new Vector3(.4f, .74f, -.2f), new Vector3(.18f, .48f, .17f), clothes);
            float faceZ = name.Contains("_1_") ? .28f : -.28f;
            Material eyes = Mat("OjosOscuros", new Color(.018f, .013f, .013f));
            Sphere("OjoIzquierdo", root, new Vector3(-.10f, 1.61f, faceZ), new Vector3(.07f, .08f, .035f), eyes);
            Sphere("OjoDerecho", root, new Vector3(.10f, 1.61f, faceZ), new Vector3(.07f, .08f, .035f), eyes);
            var mouth = Cube("Boca", root.position + new Vector3(0, 1.42f, faceZ), new Vector3(.18f, .025f, .02f), eyes);
            mouth.transform.SetParent(root, true);
            return root;
        }

        private static GameObject Cube(string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name;
            go.transform.position = pos; go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat; return go;
        }
        private static void Capsule(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            Primitive(name, PrimitiveType.Capsule, parent, pos, scale, mat);
        }
        private static void Sphere(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            Primitive(name, PrimitiveType.Sphere, parent, pos, scale, mat);
        }
        private static void Primitive(string name, PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type); go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale; go.GetComponent<Renderer>().sharedMaterial = mat;
        }
        private static Material Mat(string name, Color color)
        {
            string path = Root + "/Materials/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader); AssetDatabase.CreateAsset(mat, path);
            }
            mat.color = color; EditorUtility.SetDirty(mat); return mat;
        }
        private static GameObject FindModel(string file)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Root + "/Models" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileName(path).Equals(file, StringComparison.OrdinalIgnoreCase))
                    return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            return null;
        }
        private static AudioClip FindClip(string name)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Root + "/Audio" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileName(path).StartsWith(name, StringComparison.OrdinalIgnoreCase))
                    return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
            return null;
        }
        private static GameObject Fit(GameObject prefab, Transform anchor, float desiredHeight,
                                      bool singleBullet = false, bool assembledGun = false)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = prefab.name; instance.transform.SetParent(anchor, false);
            instance.transform.localPosition = Vector3.zero;
            var allRenderers = instance.GetComponentsInChildren<Renderer>();
            if (singleBullet)
                foreach (var renderer in allRenderers)
                    renderer.enabled = renderer.name.EndsWith(".001", StringComparison.Ordinal);
            if (assembledGun)
                foreach (var renderer in allRenderers)
                    if (renderer.name == "Circle.004" || renderer.name == "Circle.005" || renderer.name == "Cube.002")
                        renderer.enabled = false;
            var renderers = Array.FindAll(allRenderers, renderer => renderer.enabled);
            if (renderers.Length == 0) return instance;
            Bounds bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            float largest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            if (largest < .0001f) return instance;
            instance.transform.localScale *= desiredHeight / largest;
            var b2 = renderers[0].bounds;
            foreach (var renderer in renderers) b2.Encapsulate(renderer.bounds);
            instance.transform.position += anchor.position - b2.center + Vector3.up * (b2.extents.y + .035f);
            return instance;
        }
    }
}
