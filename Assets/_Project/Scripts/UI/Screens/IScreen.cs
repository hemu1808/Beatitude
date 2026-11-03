using Cysharp.Threading.Tasks;

namespace Beatitude.UI.Screens
{
    /// <summary>
    /// Contract for all managed UI screens in <see cref="ScreenNavigator"/>.
    /// </summary>
    public interface IScreen
    {
        /// <summary>Gets the canonical identifier of this screen.</summary>
        string ScreenName { get; }

        /// <summary>Gets a value indicating whether this screen is currently visible/active.</summary>
        bool IsVisible { get; }

        /// <summary>Called when the screen is pushed onto the navigation stack.</summary>
        UniTask OnEnterAsync(object parameter = null);

        /// <summary>Called when the screen is popped or replaced from the navigation stack.</summary>
        UniTask OnExitAsync();

        /// <summary>Called when another overlay screen is pushed on top of this screen.</summary>
        void OnPause();

        /// <summary>Called when the overlay screen above this screen is popped.</summary>
        void OnResume();
    }
}
