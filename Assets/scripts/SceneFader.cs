using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneFader : MonoBehaviour
{
    public float duration = .6f;
    public AnimationCurve curve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    private Image black;
    private float alpha = 1;
    private string nextScene;
    private static SceneFader current;
    public static bool IsTransitioning => current != null && current.nextScene != null;
    private void Awake()
    {
        current = this; black = GetComponent<Image>();
        if (black != null) { black.raycastTarget = false; black.color = Color.black; }
    }
    private void OnDestroy() { if (current == this) current = null; }
    private void Update()
    {
        alpha = Mathf.MoveTowards(alpha, nextScene == null ? 0 : 1, Time.unscaledDeltaTime / Mathf.Max(.01f, duration));
        if (black != null) black.color = new Color(0, 0, 0, curve == null ? alpha : curve.Evaluate(alpha));
        if (nextScene != null && alpha >= 1) SceneManager.LoadScene(nextScene);
    }
    public static void Go(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName) || IsTransitioning) return;
        if (current == null) { SceneManager.LoadScene(sceneName); return; }
        current.nextScene = sceneName;
        if (current.black != null) current.black.raycastTarget = true;
    }
}
