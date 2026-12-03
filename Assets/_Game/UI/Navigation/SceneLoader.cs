using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ulybograd.UI.Navigation
{
    public class SceneLoader : MonoBehaviour
    {
        public void LoadScene(string sceneName)
        {
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError("Scene not found: " + sceneName);
                return;
            }

            SceneManager.LoadScene(sceneName);
        }

        public void LoadMain()
        {
            LoadScene("Main");
        }

        public void LoadMatch3()
        {
            LoadScene("Match3");
        }

        public void LoadWords()
        {
            LoadScene("Words");
        }

        public void LoadQuiz()
        {
            LoadScene("Quiz");
        }

        public void LoadMemory()
        {
            LoadScene("Memory");
        }
    }
}
