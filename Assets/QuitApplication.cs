using UnityEngine;

public class QuitApplication : MonoBehaviour
{
    public void QuitGame()
    {
        // Closes the built application
        Application.Quit();

        // Exits play mode inside the Unity Editor (for testing)
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
