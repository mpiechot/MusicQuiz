#nullable enable

using Musicmania.Exceptions;
using UnityEngine;
using UnityEngine.UIElements;

namespace Musicmania.Ui.Screens
{
    /// <summary>
    ///     Retains the screen's visual tree between visits.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public abstract class ScreenBase : MonoBehaviour
    {
        private const float MinimumWidth = 360f;
        private const float MinimumHeight = 320f;

        // Density-independent units (dpi / 160) enlarged so that the 44-unit touch targets get about 53 dp (8.5 mm).
        private const float TouchZoom = 1.2f;

        // Desktop windows scale like the original design, which was laid out for a height of 720.
        private const float DesktopReferenceHeight = 720f;

        [SerializeField]
        private UIDocument? document;

        /// <summary>
        ///     Gets the root element of the screen's UI document.
        /// </summary>
        protected VisualElement Root => SerializeFieldNotAssignedException.ThrowIfNull(document).rootVisualElement;

        /// <summary>
        ///     Makes the screen visible and interactive.
        /// </summary>
        public virtual void Show() => Root.style.display = DisplayStyle.Flex;

        /// <summary>
        ///     Hides the screen and its controls.
        /// </summary>
        public virtual void Hide() => Root.style.display = DisplayStyle.None;

        /// <summary>
        ///     Keeps the screen inside the safe area and updates layout classes as the viewport changes.
        /// </summary>
        /// <remarks>
        ///     Phones and tablets use density-independent units with a touch zoom; desktop windows scale to a reference
        ///     height of 720. Very small windows fit the minimum layout into the available safe area. Insets are polled
        ///     because they can change without a resize.
        /// </remarks>
        protected void EnableResponsiveLayout()
        {
            Root.Q("shell").RegisterCallback<GeometryChangedEvent>(OnShellGeometryChanged);
            Root.schedule.Execute(UpdateViewport).Every(100);
            UpdateViewport();
        }

        private void OnShellGeometryChanged(GeometryChangedEvent evt)
        {
            var size = evt.newRect.size;
            Root.EnableInClassList("narrow", size.x < 760f);
            Root.EnableInClassList("stacked", size.x < 580f && size.y >= 400f);
            Root.EnableInClassList("compact-height", size.y < 500f);
            Root.EnableInClassList("short-height", size.y < 400f);
        }

        private void UpdateViewport()
        {
            var panel = SerializeFieldNotAssignedException.ThrowIfNull(document).panelSettings;
            if (panel.targetTexture != null)
            {
                return;
            }

            var safe = Screen.safeArea;
            if (safe.width <= 0f || safe.height <= 0f)
            {
                return;
            }

            float preferredScale;
            if (Application.isMobilePlatform)
            {
                // Some devices report no or an implausible density; fall back to a 360-unit short side then.
                var dpi = Screen.dpi;
                preferredScale = dpi >= 80f && dpi <= 1000f
                    ? dpi / 160f * TouchZoom
                    : Mathf.Min(Screen.width, Screen.height) / 360f;
            }
            else
            {
                preferredScale = Mathf.Max(1f, safe.height / DesktopReferenceHeight);
            }

            var fitScale = Mathf.Min(safe.width / MinimumWidth, safe.height / MinimumHeight);
            var scale = Mathf.Min(preferredScale, fitScale);
            if (!Mathf.Approximately(panel.scale, scale))
            {
                panel.scale = scale;
            }

            Root.style.paddingLeft = safe.xMin / scale;
            Root.style.paddingRight = (Screen.width - safe.xMax) / scale;
            Root.style.paddingTop = (Screen.height - safe.yMax) / scale;
            Root.style.paddingBottom = safe.yMin / scale;
        }
    }
}
