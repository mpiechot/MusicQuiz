#nullable enable

using UnityEngine;

namespace Musicmania.Ui.Screens
{
    /// <summary>
    /// A prefab-backed application screen.
    /// </summary>
    public abstract class ScreenBase : MonoBehaviour
    {
        public virtual void Show() => gameObject.SetActive(true);

        public virtual void Hide() => gameObject.SetActive(false);
    }
}
