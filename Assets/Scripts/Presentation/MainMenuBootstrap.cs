using GardenFight.Configuration;
using GardenFight.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GardenFight.Runtime
{
    /// <summary>Scène MainMenu : titre, terrain proposé, bouton Jouer.</summary>
    public sealed class MainMenuBootstrap : MonoBehaviour
    {
        [SerializeField] private GameDataSet dataSet;

        private void Start()
        {
            var cam = Camera.main;
            if (cam == null) { var go = new GameObject("Main Camera") { tag = "MainCamera" }; cam = go.AddComponent<Camera>(); go.AddComponent<AudioListener>(); }
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = UiKit.Deep;
            UiKit.EnsureEventSystem();
            var root = UiKit.CreateCanvas("MenuUI", 100).transform;
            UiKit.Label(root, "Garden Fight", 140, TextAlignmentOptions.Center, UiKit.Seed, new Vector2(0.1f, 0.65f), new Vector2(0.9f, 0.9f), UiKit.Zero, UiKit.Zero);
            string terrain = dataSet != null && !dataSet.IsEmpty ? dataSet.terrainName : "(données non importées : Tools > Potager Defense > Import Designer Data)";
            UiKit.Label(root, "Terrain : " + terrain, 44, TextAlignmentOptions.Center, UiKit.Cream, new Vector2(0.1f, 0.52f), new Vector2(0.9f, 0.62f), UiKit.Zero, UiKit.Zero);
            UiKit.MakeButton(root, "Jouer", UiKit.Seed, () => SceneManager.LoadScene("Garden"), new Vector2(0.35f, 0.3f), new Vector2(0.65f, 0.42f), UiKit.Zero, UiKit.Zero, 56);
            UiKit.MakeButton(root, "Quitter", UiKit.Terra, Application.Quit, new Vector2(0.35f, 0.14f), new Vector2(0.65f, 0.24f), UiKit.Zero, UiKit.Zero, 44);
        }
    }
}
