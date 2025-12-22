namespace MaskTransitions
{
    using UnityEngine;

    public class SceneSwitcher : MonoBehaviour
    {
        public string sceneToLoadName;
        public float totalTransitionTime;


        public void SwitchScene()
        {
            TransitionManager.Instance.LoadLevel(sceneToLoadName);
        }

        public void PlayTransition()
        {
            TransitionManager.Instance.PlayTransition(totalTransitionTime);
        }

    }
}
