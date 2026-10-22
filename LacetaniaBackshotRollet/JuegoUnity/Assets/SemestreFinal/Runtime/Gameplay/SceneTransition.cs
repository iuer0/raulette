// Semestre Final · Diseñado y dirigido por Isaac | MasterMind: idea, dirección artística, decisiones de diseño
// y contenido original (fotografías, modelo de Raúl, animaciones y sonidos elegidos por él). Implementado con
// asistencia de IA (Claude) siguiendo sus indicaciones. Autoría completa: Docs/AUTORIA.md.
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SemestreFinal.Gameplay
{
    /// <summary>
    /// Cambio de escena con fundido a negro: espera, oscurece, carga y vuelve a aclarar ya en la escena nueva.
    /// </summary>
    /// <remarks>
    /// Se crea solo (no hace falta ponerlo en ninguna escena) y sobrevive a la carga para hacer el fundido de entrada.
    /// Dibuja el negro con OnGUI: no necesita Canvas ni materiales.
    /// </remarks>
    public class SceneTransition : MonoBehaviour
    {
        public static bool IsLoading { get; private set; }

        /// <summary>Opacidad actual del negro (0–1). La usa el grabador de vídeo, que no ve lo dibujado con OnGUI.</summary>
        public static float Darkness => instance != null ? instance.alpha : 0f;

        private static SceneTransition instance;
        private float alpha;
        private float volume = 1f;
        private Texture2D black;

        /// <summary>Carga <paramref name="scene"/> (nombre o ruta, debe estar en Build Settings).</summary>
        public static void Load(string scene, float delay = 0f, float fadeOut = 0.8f, float fadeIn = 1.2f)
        {
            if (IsLoading) return;
            var go = new GameObject("TransicionEscena");
            DontDestroyOnLoad(go);
            go.AddComponent<SceneTransition>().StartCoroutine(go.GetComponent<SceneTransition>().Run(scene, delay, fadeOut, fadeIn));
        }

        private IEnumerator Run(string scene, float delay, float fadeOut, float fadeIn)
        {
            IsLoading = true;
            instance = this;
            black = new Texture2D(1, 1);
            black.SetPixel(0, 0, Color.black);
            black.Apply();

            // El volumen general puede ser el ajuste del jugador (p. ej. la pizarra de ajustes): se baja y se restaura ese.
            volume = AudioListener.volume;

            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            for (float t = 0f; t < fadeOut; t += Time.unscaledDeltaTime)
            {
                alpha = t / fadeOut;
                AudioListener.volume = volume * (1f - alpha);
                yield return null;
            }
            alpha = 1f;
            AudioListener.volume = 0f;

            var load = SceneManager.LoadSceneAsync(scene);
            while (!load.isDone) yield return null;
            yield return null; // Un fotograma para que la escena nueva se coloque (Start de la intro, etc.).

            AudioListener.volume = volume;
            for (float t = 0f; t < fadeIn; t += Time.unscaledDeltaTime)
            {
                alpha = 1f - t / fadeIn;
                yield return null;
            }
            IsLoading = false;
            Destroy(gameObject);
        }

        private void OnGUI()
        {
            if (alpha <= 0f || black == null) return;
            GUI.depth = -1000;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), black);
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
            if (black != null) Destroy(black);
            if (IsLoading)
            {
                IsLoading = false;
                AudioListener.volume = volume;
            }
        }
    }
}
