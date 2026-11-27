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
            var serializedPipeline = new SerializedObject(pipeline);
            const string finaleRendererPath = Root + "/Materials/FinaleRenderer.asset";
            var finaleRenderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(finaleRendererPath);
            if (finaleRenderer == null)
            {
                finaleRenderer = UnityEngine.Object.Instantiate(renderer);
                AssetDatabase.CreateAsset(finaleRenderer, finaleRendererPath);
            }
            var serializedFinaleRenderer = new SerializedObject(finaleRenderer);
            serializedFinaleRenderer.FindProperty("postProcessData").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            serializedFinaleRenderer.ApplyModifiedPropertiesWithoutUndo();
            var renderers = serializedPipeline.FindProperty("m_RendererDataList");
            renderers.arraySize = Mathf.Max(renderers.arraySize, TableCameraRig.RetroRendererIndex + 1);
            renderers.GetArrayElementAtIndex(MatchFinale.RendererIndex).objectReferenceValue = finaleRenderer;
            renderers.GetArrayElementAtIndex(TableCameraRig.RetroRendererIndex).objectReferenceValue = RetroLook.ConfigureRenderer(renderer);
            serializedPipeline.FindProperty("m_AdditionalLightShadowsSupported").boolValue = true;
            serializedPipeline.FindProperty("m_SoftShadowsSupported").boolValue = true;
            serializedPipeline.ApplyModifiedPropertiesWithoutUndo();
            pipeline.shadowDistance = 18f;
            EditorUtility.SetDirty(pipeline);
        }

        [MenuItem("Lacetania/Actualizar aspecto retro")]
        public static void UpdateRetroLook()
        {
            var scene = EditorSceneManager.OpenScene(Root + "/Scenes/Juego.unity", OpenSceneMode.Single);
            ConfigurePipeline();
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == "Linea_centro" || root.name == "Circulo_tiza")
                    UnityEngine.Object.DestroyImmediate(root);
            var view = UnityEngine.Object.FindFirstObjectByType<TableView>();
            var table = GameObject.Find("Mesa_De_Juego").transform;
            var previewSurface = table.Find("Superficie_Pintada");
            if (previewSurface != null) UnityEngine.Object.DestroyImmediate(previewSurface.gameObject);
            RetroLook.Apply(view.tableCamera, table);
            TeacherDeskLook.Apply(view);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            var menu = EditorSceneManager.OpenScene("Assets/SemestreFinal/Scenes/MainMenu.unity", OpenSceneMode.Single);
            ApplyRetroMenu();
            EditorSceneManager.SaveScene(menu);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Lacetania/Ajustar balas y fluorescentes")]
        public static void UpdateTableDetails()
        {
            var scene = EditorSceneManager.OpenScene(Root + "/Scenes/Juego.unity", OpenSceneMode.Single);
            var view = UnityEngine.Object.FindFirstObjectByType<TableView>();
            AulaEnvironment.SeatRounds(GameObject.Find("Mesa_De_Juego").transform, view.bulletProps);
            CinematicEffects.ConfigureCeilingLights(GameObject.Find("Aula_Profesores_Referencia").transform);
            EditorSceneManager.SaveScene(scene);
        }

        private static void ApplyRetroMenu()
        {
            var camera = Camera.main;
            camera.GetUniversalAdditionalCameraData().SetRenderer(TableCameraRig.RetroRendererIndex);
            EditorUtility.SetDirty(camera.GetUniversalAdditionalCameraData());
            RetroLook.DressMenu(GameObject.Find("Tablon_Menu").transform);
            var doorTransform = GameObject.Find("Puerta_Salida").transform;
            RetroLook.LightDoor(doorTransform);
            var door = doorTransform.position;
            var destination = GameObject.Find("Destino_Aula").transform;
            destination.position = new Vector3(door.x, 1.48f, door.z - 1.72f);
            destination.LookAt(new Vector3(door.x, 1.34f, door.z));
            EntranceArtSetup.ApplyToMenu();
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
            bridge.creditsMusic = FindClip("Dystopia");
            ApplyRetroMenu();
            var settingsLamp = GameObject.Find("Luz_pizarra_ajustes");
            if (settingsLamp == null) settingsLamp = new GameObject("Luz_pizarra_ajustes");
            settingsLamp.transform.position = new Vector3(4.1f, 1.9f, 4.85f);
            var boardLight = settingsLamp.GetComponent<Light>();
            if (boardLight == null) boardLight = settingsLamp.AddComponent<Light>();
            boardLight.type = LightType.Point;
            boardLight.range = 3f;
            boardLight.intensity = 1.4f;
            boardLight.shadows = LightShadows.None;
            var serializedController = new SerializedObject(controller);
            serializedController.FindProperty("confirmClip").objectReferenceValue = FindClip("button01");
            var options = serializedController.FindProperty("options");
            for (int i = options.arraySize - 1; i >= 0; i--)
            {
                var entry = options.GetArrayElementAtIndex(i);
                if (!(entry.objectReferenceValue is MenuOption option) || option.OptionKind != MenuOption.Kind.PrivateMatch)
                    continue;
                entry.objectReferenceValue = null;
                options.DeleteArrayElementAtIndex(i);
                UnityEngine.Object.DestroyImmediate(option.gameObject);
            }
            serializedController.ApplyModifiedPropertiesWithoutUndo();
            for (int i = 0; i < options.arraySize; i++)
            {
                var option = (MenuOption)options.GetArrayElementAtIndex(i).objectReferenceValue;
                Vector3 position = option.transform.localPosition;
                position.y = .40f - i * .27f;
                option.transform.localPosition = position;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void BuildTableScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.28f,.29f,.30f);
            RenderSettings.fog = false;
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

            var tableOrigin = AulaEnvironment.Create(scene);
            var camObj = new GameObject("Camara_mesa"); camObj.tag = "MainCamera";
            var cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = 66; cam.nearClipPlane = .025f; cam.farClipPlane = 60;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.025f, .02f, .02f);
            camObj.AddComponent<AudioListener>();
            var seats = new Transform[2];
            seats[0] = new GameObject("Vista_jugador_1").transform;
            seats[0].position = new Vector3(0, 1.45f, -1.10f);
            seats[0].LookAt(new Vector3(0, 1.01f, .08f));
            seats[1] = new GameObject("Vista_jugador_2").transform;
            seats[1].position = new Vector3(0, 1.45f, 1.10f);
            seats[1].LookAt(new Vector3(0, 1.01f, -.08f));
            camObj.transform.SetPositionAndRotation(seats[0].position, seats[0].rotation);
            var cameraRig = camObj.AddComponent<TableCameraRig>();
            cameraRig.sceneCamera = cam;
            cameraRig.seats = seats;
            var selfHitOverlay = camObj.AddComponent<SelfHitOverlay>();

            var figures = new Transform[2];
            figures[0] = GuilleImport.Create();
            figures[1] = RaulImport.Create();
            var raulArms = RaulImport.CreateFirstPersonArms(figures[1]);
            var guilleArms = GuilleImport.CreateFirstPersonArms(figures[0]);
            var electric = Mat("DescargaCian", new Color(.28f, .88f, 1f));
            electric.EnableKeyword("_EMISSION");
            electric.SetColor("_EmissionColor", new Color(.45f, 2.0f, 3.0f));
            for (int p = 0; p < figures.Length; p++)
            {
                var hit = figures[p].gameObject.AddComponent<PlayerHitEffect>();
                hit.sparkMaterial = electric;
                hit.isVehicle = false;
            }
            for (int p = 0; p < 2; p++)
            {
                var spot = figures[p].gameObject.AddComponent<WorldHotspot>();
                spot.role = WorldHotspot.Role.Body; spot.owner = p;
            }
            for (int p = 0; p < 2; p++)
            {
                float z = p == 0 ? -.535f : .535f;
                var root = new GameObject("Marca_TU_J" + (p + 1)).transform;
                root.position = new Vector3(0,.944f,z);
                var target = Cube("Zona_clicable", root.position, new Vector3(.18f,.008f,.09f), black);
                target.transform.SetParent(root, true);
                target.GetComponent<Renderer>().enabled = false;
                var spot = root.gameObject.AddComponent<WorldHotspot>();
                spot.role = WorldHotspot.Role.SelfTarget; spot.owner = p;
            }

            var gun = new GameObject("Arma_animada").transform;
            gun.position = new Vector3(0,.92f,-.035f);
            gun.rotation = Quaternion.Euler(0, 13, 0);
            var gunHit = gun.gameObject.AddComponent<BoxCollider>();
            gunHit.center = new Vector3(0,.03f,0); gunHit.size = new Vector3(.27f,.06f,.19f);
            var gunSpot = gun.gameObject.AddComponent<WorldHotspot>(); gunSpot.role = WorldHotspot.Role.Gun;
            var gunVisual = new GameObject("Soporte_modelo_pistola").transform;
            gunVisual.SetParent(gun, false);
            gunVisual.localPosition = new Vector3(0,.065f,0);
            var gunPrefab = FindModel("model.fbx");
            if (gunPrefab != null)
            {
                var instance = Fit(gunPrefab, gunVisual, .28f, false, true);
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
            flashObj.transform.localPosition = new Vector3(0, gunPrefab != null ? .067f : .12f,
                                                           gunPrefab != null ? .161f : .77f);
            flashObj.AddComponent<MuzzleParticles>();
            var flashLight = flashObj.AddComponent<Light>(); flashLight.type = LightType.Point;
            flashLight.range = .60f; flashLight.intensity = 1.8f;
            flashLight.color = new Color(1f, .60f, .25f);
            flashLight.shadows = LightShadows.None;
            flashObj.SetActive(false);
            if(gunPrefab!=null)
            {
                gunVisual.localRotation=Quaternion.Euler(0,0,88f);
                bool first=true;Bounds restBounds=default;
                foreach(var renderer in gunVisual.GetComponentsInChildren<Renderer>())
                    if(renderer.enabled)
                    {
                        if(first){restBounds=renderer.bounds;first=false;}else restBounds.Encapsulate(renderer.bounds);
                    }
                // Rest on the actual classroom surface rather than hovering at
                // the old table's display offset.
                if(!first)gunVisual.position+=Vector3.up*(.906f-restBounds.min.y);
                Debug.Log("[Aula] Arma apoyada sobre la mesa; espesor="+restBounds.size.y);
            }

            var rounds = new Transform[8];
            var bulletPrefab = FindModel("9mm.fbx");
            for (int i = 0; i < rounds.Length; i++)
            {
                var anchor = new GameObject("Bala_visible_" + (i + 1)).transform;
                anchor.position = new Vector3(i<4 ? -.215f : .215f,.914f,-.09f+(i%4)*.06f);
                if (bulletPrefab != null) Fit(bulletPrefab, anchor, .045f, true);
                else
                {
                    var round = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    round.transform.SetParent(anchor, false);
                    round.transform.localScale = new Vector3(.02f, .05f, .02f);
                    round.GetComponent<Renderer>().sharedMaterial = metal;
                }
                rounds[i] = anchor;
            }
            AulaEnvironment.SeatRounds(tableOrigin, rounds);

            var slots = new WorldHotspot[16];
            for (int p = 0; p < 2; p++)
                for (int i = 0; i < 8; i++)
                {
                    // Fill the outside corners first, alternating sides from each seat.
                    float side = (i % 2 == p) ? -1f : 1f;
                    float x = side * (i < 4 ? .33f : .13f);
                    float z = (p == 0 ? -1 : 1) * (.49f - (i / 2 % 2) * .18f);
                    var root = new GameObject($"Objeto_J{p + 1}_{i + 1}").transform;
                    root.position = new Vector3(x,.908f,z);
                    var card = Cube("Ficha_clicable", root.position+Vector3.up*.0375f,
                                    new Vector3(.18f,.075f,.155f), tray);
                    card.transform.SetParent(root, true);
                    card.GetComponent<Renderer>().enabled = false;
                    var spot = root.gameObject.AddComponent<WorldHotspot>();
                    spot.role = WorldHotspot.Role.Item; spot.owner = p; spot.index = i;
                    spot.modelAnchor = new GameObject("Modelo_objeto").transform;
                    spot.modelAnchor.SetParent(root, false);
                    spot.modelAnchor.localPosition = new Vector3(0,.006f,0);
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
                float x = p == 0 ? -.435f : .435f;
                var bar = new GameObject("Vidas_J" + (p + 1)).transform;
                bar.position = new Vector3(x,.915f,0);
                lifeBars[p] = bar;
                Primitive("Soporte_vidas", PrimitiveType.Cube, bar, Vector3.zero,
                          new Vector3(.055f,.014f,.44f), metal);
                for (int i = 0; i < 6; i++)
                {
                    Vector3 place = new Vector3(0,.015f,-.17f+i*.068f);
                    Primitive("Casilla_vida", PrimitiveType.Cylinder, bar, place,
                              new Vector3(.025f,.004f,.025f), inactiveLife);
                    var life = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    life.name = "Vida_" + (i + 1);
                    life.transform.SetParent(bar, false);
                    life.transform.localPosition = place + Vector3.up*.008f;
                    life.transform.localScale = new Vector3(.027f,.012f,.027f);
                    life.GetComponent<Renderer>().sharedMaterial = activeLife[p];
                    lifeTokens[p * 6 + i] = life.transform;
                }
            }

            // Keep the source fluorescents; add soft fills for readable faces and items.
            for(int p=0;p<2;p++)
            {
                var fill=new GameObject("Relleno_partida_J"+(p+1)).AddComponent<Light>();
                fill.transform.position=new Vector3(p==0 ? -.6f:.6f,1.9f,p==0 ? -.4f:.4f);
                fill.type=LightType.Point;fill.range=2.8f;fill.intensity=.35f;
                fill.color=new Color(.95f,.96f,1f);fill.shadows=LightShadows.None;
            }
            var systems = new GameObject("Sistemas");
            var audio = systems.AddComponent<GameAudio>();
            audio.gameMusic = FindClip("Piano Black");
            audio.endingMusic = FindClip("Liquid Smooth (Lumatone Version)");
            audio.shotLive = FindClip("DisparoRealCorto");
            audio.shotBlank = FindClip("Disparo Falso"); audio.click = FindClip("button01");
            audio.item = FindClip("Clic03"); audio.reload = FindClip("button04"); audio.hurt = FindClip("Latidos");
            var view = systems.AddComponent<TableView>();
            view.gun = gun; view.gunModel = gunPrefab != null ? gunVisual : null;
            view.raul = figures[1].GetComponent<RaulAnimation>();
            view.raul.opponent = figures[0];
            view.guille = figures[0].GetComponent<RaulAnimation>();
            view.guille.opponent = figures[1];
            var raulFlash = UnityEngine.Object.Instantiate(flashObj, figures[1]);
            raulFlash.name = "Fogonazo_Raul";
            raulFlash.transform.localPosition = Vector3.zero;
            raulFlash.transform.localRotation = Quaternion.identity;
            raulFlash.transform.localScale = Vector3.one * .55f;
            view.raul.flash = raulFlash.transform;
            view.raul.flashLight = raulFlash.GetComponent<Light>();
            view.raul.SetFlash(false);
            view.raul.Sample(1);
            var guilleFlash = UnityEngine.Object.Instantiate(flashObj, figures[0]);
            guilleFlash.name = "Fogonazo_Guille";
            guilleFlash.transform.localPosition = Vector3.zero;
            guilleFlash.transform.localRotation = Quaternion.identity;
            guilleFlash.transform.localScale = Vector3.one * .55f;
            view.guille.flash = guilleFlash.transform;
            view.guille.flashLight = guilleFlash.GetComponent<Light>();
            view.guille.SetFlash(false);
            view.guille.Sample(1);
            view.firstPersonRaulArms = raulArms;
            view.players = figures; view.firstPersonArms = guilleArms; view.muzzleFlash = flashObj.transform;
            view.flashLight = flashLight; view.bulletProps = rounds; view.tableCamera = cam;
            view.selfHitOverlay = selfHitOverlay;
            view.liveShellMaterial = TexturedMat("BalaRealRoja", "Bullet_9mm_low_DefaultMaterial_BaseColor.png", new Color(.98f, .28f, .20f));
            view.blankShellMaterial = TexturedMat("BalaFogueoAzul", "Bullet_9mm_low_DefaultMaterial_BaseColor.png", new Color(.22f, .55f, 1f));
            view.liveShellMaterial.SetFloat("_Metallic", .36f);
            view.blankShellMaterial.SetFloat("_Metallic", .36f);
            view.seats = seats; view.itemSlots = slots; view.cameraRig = cameraRig;
            view.lifeTokens = lifeTokens; view.lifeBars = lifeBars;
            view.itemModels = new[] { (GameObject)null, FindModel("White Monster color mm.obj"), FindModel("Handcuffs.obj"),
                                      FindModel("lupa-sketchfab.fbx"), FindModel("pillbottle.fbx"), FindModel("CP.obj"),
                                      AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Cigarrillo.prefab") };
            view.itemMaterials = new[]
            {
                null,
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
            CinematicEffects.Configure(view);
            RetroLook.Apply(cam, tableOrigin);
            TeacherDeskLook.Apply(view);
            ItemAnimationImport.Configure(view);
            CharacterSelectionSetup.Configure(view);
            FinalRoomBuilder.Configure();
            PrefabUtility.SaveAsPrefabAsset(figures[0].gameObject,
                "Assets/Juego/Models/Personajes/Guille/Guille_Final.prefab");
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
