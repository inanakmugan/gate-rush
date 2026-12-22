using UnityEngine;

namespace GateRush.Runtime
{
    /// <summary>
    /// Fills the camera's view behind the board with the theme's sky (Module
    /// 50): the top of its painting, blurred ahead of time by Build UI Art,
    /// drawn by one renderer, "Sky", a child of this object, that covers the
    /// whole view at the sprite's own aspect, cropped and centred, never
    /// stretched. No vignette lies over it. Refitted whenever the camera is.
    /// </summary>
    public sealed class BackgroundView : MonoBehaviour
    {
        /// <summary>The name of the sky's renderer under this object.</summary>
        public const string SkyName = "Sky";

        private RuntimeConfig config;
        private SpriteRenderer sky;

        /// <summary>
        /// Binds the view to <paramref name="config"/>, creating the sky's
        /// renderer the first time. It shows nothing until
        /// <see cref="Show"/>. Call before <see cref="Fit"/>.
        /// </summary>
        public void Initialize(RuntimeConfig config)
        {
            this.config = config;
            if (sky == null)
            {
                var go = new GameObject(SkyName);
                go.transform.SetParent(transform, false);
                sky = go.AddComponent<SpriteRenderer>();
            }

            sky.sharedMaterial = config.SpriteMaterial;
            sky.color = Color.white;
            sky.sortingOrder = config.BackgroundOrder;
        }

        /// <summary>
        /// Shows <paramref name="theme"/>'s sky. Changes the sprite only when it
        /// differs; call <see cref="Fit"/> after it, as the new sprite may have
        /// another aspect.
        /// </summary>
        public void Show(Theme theme)
        {
            if (sky != null && theme != null && sky.sprite != theme.Sky)
            {
                sky.sprite = theme.Sky;
            }
        }

        /// <summary>
        /// Centres the sky on <paramref name="camera"/> and scales it, at its
        /// own aspect, to cover the camera's whole orthographic view. Call
        /// after every change to the camera's size, position or aspect, and
        /// after <see cref="Show"/>.
        /// </summary>
        public void Fit(Camera camera)
        {
            if (config == null || sky == null || sky.sprite == null)
            {
                return;
            }

            var cameraPosition = camera.transform.position;
            transform.position = new Vector3(cameraPosition.x, cameraPosition.y, transform.position.z);

            var height = camera.orthographicSize * 2f;
            Cover(sky, new Vector2(height * camera.aspect, height));
        }

        /// <summary>
        /// The uniform scale at which a sprite of <paramref name="spriteSize"/>
        /// covers <paramref name="view"/>: the larger of the two ratios, so
        /// one side fits and the other overhangs, cropped evenly.
        /// </summary>
        public static float CoverScale(Vector2 spriteSize, Vector2 view) =>
            Mathf.Max(view.x / spriteSize.x, view.y / spriteSize.y);

        private static void Cover(SpriteRenderer renderer, Vector2 view)
        {
            var scale = CoverScale(renderer.sprite.bounds.size, view);
            renderer.transform.localPosition = Vector3.zero;
            renderer.transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
