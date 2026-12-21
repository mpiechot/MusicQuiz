#nullable enable

using UnityEngine;

namespace Musicmania.Ui.Screens
{
    public abstract class ScreenBase : MonoBehaviour
    {
        /// <summary>
        ///     Shows the screen.
        /// </summary>
        public virtual void Show()
        {
            gameObject.SetActive(true);
        }

        /// <summary>
        ///     Hides the screen.
        /// </summary>
        public virtual void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
