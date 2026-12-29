using UnityEngine;
using UnityEngine.SceneManagement;

public class NextLevel : MonoBehaviour
{
    public int indiceEscena;
    public void levelTrial()
    {
        SceneManager.LoadScene(indiceEscena);
    }
}
