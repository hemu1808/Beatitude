using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Beatitude.Infrastructure.AssetManagement
{
    /// <summary>
    /// Canonical Addressables keys and labels per the Phase 4.3 specification.
    /// No direct Resources.Load or inspector-hardcoded asset paths in runtime systems.
    /// </summary>
    public static class AddressableKeys
    {
        public const string TileStoneFloor = "Tiles/Tile_Stone_Floor";
        public const string TileStoneWall = "Tiles/Tile_Stone_Wall";
        public const string PlayerOrbStone = "Player/Orb_Stone";
        public const string PlayerOrbGarden = "Player/Orb_Garden";
        public const string VfxCollectOrb = "VFX/Collect_Orb";
        public const string VfxLevelComplete = "VFX/Level_Complete";
        public const string UiScreenMainMenu = "UI/Screen_MainMenu";
        public const string UiScreenGameplayHud = "UI/Screen_GameplayHUD";
        public const string AudioFmodMasterBank = "Audio/FMOD_Master.bank";
    }

    /// <summary>
    /// Contract for asynchronous Addressable asset loading and lifetime management.
    /// </summary>
    public interface IAddressableLoader
    {
        /// <summary>
        /// Asynchronously loads a single asset by its Addressable key.
        /// </summary>
        UniTask<T> LoadAsync<T>(string address) where T : Object;

        /// <summary>
        /// Asynchronously loads all assets matching an Addressable label.
        /// </summary>
        UniTask<IList<T>> LoadAllAsync<T>(string label) where T : Object;

        /// <summary>
        /// Releases a previously loaded asset instance.
        /// </summary>
        void Release<T>(T asset) where T : Object;

        /// <summary>
        /// Releases all cached asset handles managed by this loader.
        /// </summary>
        void ReleaseAll();
    }
}
