using GardenFight.Configuration;
using GardenFight.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GardenFight.Runtime
{
    /// <summary>Scène MainMenu : titre, terrain proposé, bouton Jouer (même habillage que la partie).</summary>
    public sealed class MainMenuBootstrap : MonoBehaviour
    {
        [SerializeField] private GameDataSet dataSet;

        private void Start()
        {
            var cam = Camera.main;
            if (cam == null) { var go = new GameObject("Main Camera") { tag = "MainCamera" }; cam = go.AddComponent<Camera>(); go.AddComponent<AudioListener>(); }
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Pal.Forest;
            var bg = new GameObject("Backdrop"); var sr = bg.AddComponent<SpriteRenderer>(); sr.sprite = UiStyle.Backdrop(); sr.sortingOrder = -100;
            cam.orthographic = true; cam.orthographicSize = 5f; bg.transform.localScale = new Vector3(10f * cam.aspect / 256f * 1.05f, 10f / 144f * 1.05f, 1f); bg.transform.position = new Vector3(0, 0, 5f);
            UiKit.EnsureEventSystem();
            var root = UiKit.CreateCanvas("MenuUI", 100).transform;
            var title = UiKit.Text(root, "Garden Fight", 120, 700, Pal.Seed, TextAlignmentOptions.Center, new Vector2(0.1f, 0.62f), new Vector2(0.9f, 0.9f), Vector2.zero, Vector2.zero); UiKit.Shadow(title, Pal.Forest);
            string terrain = dataSet != null && !dataSet.IsEmpty ? dataSet.terrainName : "(données non importées : Tools > Potager Defense > Import Designer Data)";
            UiKit.Text(root, "Terrain : " + terrain, 30, 500, Pal.Cream, TextAlignmentOptions.Center, new Vector2(0.1f, 0.5f), new Vector2(0.9f, 0.6f), Vector2.zero, Vector2.zero);
            var play = UiKit.StyledButton(root, "Jouer", UiStyle.Go, Corner.BC, 0, 230, 360, 100, () => SceneManager.LoadScene("Garden"));
            UiKit.TextAt(play.transform, "Jouer", 44, 700, Pal.Brown, TextAlignmentOptions.Center, Corner.TL, 0, 0, 360, 100);
            var quit = UiKit.StyledButton(root, "Quitter", UiStyle.Pill, Corner.BC, 0, 110, 240, 54, Application.Quit);
            UiKit.TextAt(quit.transform, "Quitter", 24, 700, Pal.Brown, TextAlignmentOptions.Center, Corner.TL, 0, 0, 240, 54);
        }
    }
}
