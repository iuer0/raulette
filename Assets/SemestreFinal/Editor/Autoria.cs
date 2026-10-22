// Semestre Final · Diseñado y dirigido por Isaac | MasterMind: idea, dirección artística, decisiones de diseño
// y contenido original (fotografías, modelo de Raúl, animaciones y sonidos elegidos por él). Implementado con
// asistencia de IA (Claude) siguiendo sus indicaciones. Autoría completa: Docs/AUTORIA.md.
using UnityEditor;
using UnityEngine;

namespace SemestreFinal.Editor
{
    /// <summary>
    /// Autoría de los recursos de Isaac | MasterMind guardada en los metadatos de Unity (campo userData de cada .meta),
    /// para que viaje con el archivo y no dependa solo de los créditos. Registro completo: Docs/AUTORIA.md.
    /// </summary>
    /// <remarks>
    /// Es información, no un bloqueo: se puede leer, cambiar o borrar como cualquier otro ajuste del importador.
    /// Menú: Semestre Final ▸ Autoría ▸ Escribir metadatos / Mostrar.
    /// </remarks>
    public static class Autoria
    {
        private const string Raul = "Assets/SemestreFinal/Art/Characters/Raul";
        private const string Firma = "Isaac | MasterMind";

        private static readonly (string path, string credit)[] Credits =
        {
            ("Assets/SemestreFinal/Scenes/MainMenu.unity",
                $"Designed and directed by {Firma} · Visual direction: Isaac · Menú diegético principal"),
            ("Assets/SemestreFinal/Scenes/AulaProfesores.unity",
                $"Designed and directed by {Firma} · Escena de inicio y aula reconstruida a partir de fotografías del aula real tomadas por Isaac"),
            ($"{Raul}/T_Raul_Cara.jpg",
                $"Original asset by MasterMind · Fotografía original de Isaac, editada y preparada por {Firma}"),
            ($"{Raul}/T_Raul_Camiseta.png",
                $"Original asset by MasterMind · Estampado de la camiseta preparado por {Firma}"),
            ($"{Raul}/Raul_Sentado.fbx",
                $"Personaje Raúl creado por {Firma} (fotografías, texturas y preparación en Blender) sobre la base CC0 \"Lowpoly Human Rigged\" (Blend Swap #91580)"),
            ($"{Raul}/Mixamo/Raul_Aplauso.fbx",
                $"Modelo de {Firma} · Animación de Mixamo (Adobe) buscada, seleccionada e integrada por Isaac para la escena de inicio"),
            ($"{Raul}/Mixamo/Raul_Reposo.fbx",
                $"Modelo de {Firma} · Animación de Mixamo (Adobe) buscada, seleccionada e integrada por Isaac para la escena de inicio"),
            ($"{Raul}/Mixamo/Raul_Apoyarse.fbx",
                $"Modelo de {Firma} · Animación de Mixamo (Adobe) buscada, seleccionada e integrada por Isaac para la escena de inicio"),
            ("Assets/SemestreFinal/Art/Audio/Aplauso/Palmada_1.wav", $"Sonido elegido, recortado e integrado por {Firma} (audio de origen externo)"),
            ("Assets/SemestreFinal/Art/Audio/Aplauso/Palmada_2.wav", $"Sonido elegido, recortado e integrado por {Firma} (audio de origen externo)"),
            ("Assets/SemestreFinal/Art/Audio/Aplauso/Palmada_3.wav", $"Sonido elegido, recortado e integrado por {Firma} (audio de origen externo)"),
            ("Assets/SemestreFinal/Art/Audio/Aplauso/Palmada_4.wav", $"Sonido elegido, recortado e integrado por {Firma} (audio de origen externo)"),
        };

        /// <summary>Uso por comandos: ... -executeMethod SemestreFinal.Editor.Autoria.Apply -quit</summary>
        [MenuItem("Semestre Final/Autoría/Escribir metadatos")]
        public static void Apply()
        {
            int written = 0;
            foreach (var (path, credit) in Credits)
            {
                var importer = AssetImporter.GetAtPath(path);
                if (importer == null)
                {
                    Debug.LogWarning($"[Instituto] Autoría: no existe {path}");
                    continue;
                }
                if (importer.userData == credit) continue;
                importer.userData = credit;
                importer.SaveAndReimport();
                written++;
            }
            Debug.Log($"[Instituto] Autoría: {written} metadatos escritos ({Credits.Length} recursos registrados).");
        }

        [MenuItem("Semestre Final/Autoría/Mostrar")]
        public static void Show()
        {
            foreach (var (path, _) in Credits)
            {
                var importer = AssetImporter.GetAtPath(path);
                Debug.Log($"{path}\n    {(importer != null ? importer.userData : "(no existe)")}");
            }
        }
    }
}
