using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Lacetania.Roulette;
namespace Lacetania.Editor
{
    public static class JoanRamonImport
    {
        private const string Folder = "Assets/Juego/Models/Personajes/JoanRamon";
        [Serializable] private class MaterialInfo
        {
            public string name, texture;
            public float[] color;
            public float roughness, metallic;
            public bool clampTexture;
        }
        [Serializable] private class Manifest { public MaterialInfo[] materials; }
        public static Transform CreateFirstPersonArms(Transform character)
        {
            var copy = UnityEngine.Object.Instantiate(character.gameObject);
            copy.name = "Brazos_propios_JoanRamon_J1";
            var driver = copy.GetComponent<RaulAnimation>();
            driver.Sample(1);
            UnityEngine.Object.DestroyImmediate(driver.animatedGun.gameObject);
            UnityEngine.Object.DestroyImmediate(driver);
            foreach (var collider in copy.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(collider);
            foreach (var hotspot in copy.GetComponentsInChildren<WorldHotspot>(true)) UnityEngine.Object.DestroyImmediate(hotspot);
            var skin = copy.GetComponentInChildren<SkinnedMeshRenderer>();
            var mesh = UnityEngine.Object.Instantiate(skin.sharedMesh);
            var weights = mesh.boneWeights;
            bool Arm(int bone) => bone >= 0 && bone < skin.bones.Length &&
                (skin.bones[bone].name.Contains("forearm") ||
                 skin.bones[bone].name.Contains("hand") || skin.bones[bone].name.Contains("palm") ||
                 skin.bones[bone].name.Contains("thumb") || skin.bones[bone].name.Contains("f_"));
            bool Keep(int vertex)
            {
                var w = weights[vertex];
                float sum = (Arm(w.boneIndex0) ? w.weight0 : 0) + (Arm(w.boneIndex1) ? w.weight1 : 0) +
                            (Arm(w.boneIndex2) ? w.weight2 : 0) + (Arm(w.boneIndex3) ? w.weight3 : 0);
                return sum > .45f;
            }
            for (int part = 0; part < mesh.subMeshCount; part++)
            {
                var source = mesh.GetTriangles(part);
                var triangles = new System.Collections.Generic.List<int>();
                for (int i = 0; i < source.Length; i += 3)
                    if (Keep(source[i]) && Keep(source[i+1]) && Keep(source[i+2]))
                    { triangles.Add(source[i]); triangles.Add(source[i+1]); triangles.Add(source[i+2]); }
                mesh.SetTriangles(triangles,part);
            }
            string path = Folder + "/JoanRamon_Brazos.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) { EditorUtility.CopySerialized(mesh,existing); UnityEngine.Object.DestroyImmediate(mesh); mesh=existing; }
            else AssetDatabase.CreateAsset(mesh,path);
            skin.sharedMesh=mesh;
            skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            copy.transform.position += new Vector3(0,0,.04f);
            copy.SetActive(false);
            return copy.transform;
        }
        public static Transform Create()
        {
            string path = Folder + "/JoanRamon_Final.fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (importer == null) throw new Exception("Falta JoanRamon_Final.fbx; ejecutar Tools/export_joan_ramon.py con Blender.");
            importer.animationType = ModelImporterAnimationType.Legacy;
            importer.importAnimation = true;
            importer.animationCompression = ModelImporterAnimationCompression.Off;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.clipAnimations = new[] { new ModelImporterClipAnimation {
                name = "JoanRamon_Coger_Apuntar_Disparar", firstFrame = 0, lastFrame = 103,
                loopTime = false, wrapMode = WrapMode.ClampForever } };
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.SaveAndReimport();
            var root = new GameObject("Jugador_1_JoanRamon_Final").transform;
            root.position = new Vector3(0,.075f,-.92f);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            instance.transform.SetParent(root, false);
            instance.transform.localScale = Vector3.one * .91f;
            // JoanRamon occupies the opposite seat and faces +Z.
            instance.transform.localRotation = Quaternion.identity;
            var animation = instance.GetComponent<Animation>();
            if (animation != null) { animation.playAutomatically = false; animation.enabled = false; }
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(Folder + "/materials.json"));
            var materials = new Material[manifest.materials.Length];
            for (int i = 0; i < materials.Length; i++)
            {
                var info = manifest.materials[i];
                string materialPath = Folder + "/JoanRamon_" + i + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, materialPath); }
                mat.name = info.name;
                mat.color = new Color(info.color[0],info.color[1],info.color[2],info.color[3]).gamma;
                mat.mainTexture = null;
                if (!string.IsNullOrEmpty(info.texture))
                {
                    string texturePath = Folder + "/Textures/" + info.texture;
                    var textureImporter = AssetImporter.GetAtPath(texturePath) as TextureImporter;
                    if (textureImporter == null) throw new Exception("Falta la textura de JoanRamon: " + info.texture);
                    var wrap = info.clampTexture ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                    if (textureImporter.wrapMode != wrap)
                    {
                        textureImporter.wrapMode = wrap;
                        textureImporter.SaveAndReimport();
                    }
                    mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
                }
                TeacherDeskLook.MatteCharacterMaterial(mat);
                materials[i] = mat;
            }
            var driver = root.gameObject.AddComponent<RaulAnimation>();
            driver.model = instance.transform;
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview")) driver.take = clip;
            driver.thighs=new Transform[2];driver.shins=new Transform[2];driver.feet=new Transform[2];
            foreach (var t in instance.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "ANIM_Pistola") driver.animatedGun = t;
                if (t.name == "DEF-upper_arm.R") driver.rightUpperArm = t;
                if (t.name == "DEF-forearm.R") driver.rightForearm = t;
                if (t.name == "DEF-hand.R") driver.rightHand = t;
                if (t.name == "DEF-spine.006") driver.head = t;
                if (t.name == "JoanRamon_Muzzle") driver.muzzle = t;
                if (t.name == "JoanRamon_Muzzle_Aim") driver.muzzleAim = t;
                if (t.name == "DEF-upper_arm.L") driver.leftUpperArm=t;
                if (t.name == "DEF-forearm.L") driver.leftForearm=t;
                if (t.name == "DEF-hand.L") driver.leftHand=t;
                for(int leg=0;leg<2;leg++)
                {
                    string side=leg==0 ? ".L" : ".R";
                    if(t.name=="DEF-thigh"+side)driver.thighs[leg]=t;
                    if(t.name=="DEF-shin"+side)driver.shins[leg]=t;
                    if(t.name=="DEF-foot"+side)driver.feet[leg]=t;
                }
            }
            foreach (var r in instance.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name == "Mesh")
                {
                    var assigned = r.sharedMaterials;
                    for (int slot = 0; slot < assigned.Length; slot++)
                    {
                        string name = assigned[slot] != null ? assigned[slot].name : "";
                        int index = Array.FindIndex(manifest.materials, m => m.name == name);
                        Debug.Log("[JoanRamonImport] slot " + slot + " " + name + " -> " + index);
                        if (index < 0) throw new Exception("Material de JoanRamon no reconocido: " + name);
                        assigned[slot] = materials[index];
                    }
                    r.sharedMaterials = assigned;
                }
                else r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Juego/Materials/ArmaTexturizada.mat");
                if (r is SkinnedMeshRenderer skinned) skinned.updateWhenOffscreen = true;
            }
            GuilleFaceNormals.Apply(root, "JoanRamon", new[] { "Textura en cara, no cabeza", "Material.001" });
            if (driver.take == null || driver.animatedGun == null || driver.head == null) throw new Exception("Exportación de JoanRamon incompleta");
            var gunHit = driver.animatedGun.gameObject.AddComponent<BoxCollider>();
            var gunMesh = driver.animatedGun.GetComponent<MeshFilter>().sharedMesh;
            gunHit.center = gunMesh.bounds.center;
            gunHit.size = gunMesh.bounds.size + Vector3.one * .00025f;
            driver.animatedGun.gameObject.AddComponent<WorldHotspot>().role = WorldHotspot.Role.Gun;
            driver.Sample(1);
            var hit = root.gameObject.AddComponent<BoxCollider>();
            hit.center = new Vector3(0,.99f,0); hit.size = new Vector3(.64f,.83f,.46f);
            driver.ShowGun(false);
            return root;
        }
    }
}
