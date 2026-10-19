using UnityEngine;

namespace Lacetania.Roulette
{
    // Viñeta roja breve y sin panel opaco cuando una bala real alcanza al jugador local.
    public sealed class SelfHitOverlay : MonoBehaviour
    {
        private Texture2D border;
        private float startedAt = -10f;
        private float duration;

        public void Trigger(float seconds = .9f)
        {
            startedAt = Time.time;
            duration = seconds;
        }

        private void OnGUI()
        {
            if (duration <= 0 || Time.time >= startedAt + duration) return;
            if (border == null) CreateBorder();
            float elapsed = (Time.time - startedAt) / duration;
            float opacity = Mathf.Clamp01(1f - elapsed);
            opacity = Mathf.Min(1f, opacity * 1.1f);
            Color previous = GUI.color;
            int previousDepth = GUI.depth;
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.depth = -50;
            GUI.matrix = Matrix4x4.identity;
            GUI.color = new Color(1f, 1f, 1f, opacity);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), border, ScaleMode.StretchToFill, true);
            GUI.color = previous;
            GUI.matrix = previousMatrix;
            GUI.depth = previousDepth;
        }

        private void CreateBorder()
        {
            const int size = 128;
            border = new Texture2D(size, size, TextureFormat.RGBA32, false);
            border.name = "Borde_rojo_impacto";
            border.wrapMode = TextureWrapMode.Clamp;
            border.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float edge = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                float alpha = Mathf.Pow(1f - Mathf.Clamp01(edge / 27f), 2f) * .82f;
                pixels[y * size + x] = new Color32(150, 5, 4, (byte)(alpha * 255));
            }
            border.SetPixels32(pixels);
            border.Apply(false, true);
        }

        private void OnDestroy()
        {
            if (border != null) Destroy(border);
        }
    }
}
