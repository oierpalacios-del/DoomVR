using UnityEngine;

public class Orquestrador : MonoBehaviour
{
    public AudioSource[] audios;
    bool finished = true;
    int index;
    private void Start()
    {
        index = 0;
    }
    //cancion random de batalla
    void Update()
    {
        finished = audios[index].isPlaying;
        if (finished)
        {
            index = Random.Range(0, audios.Length - 1);
            Debug.Log(audios.Length - 1);
            Debug.Log(audios.Length);
            audios[index].PlayDelayed(2f);
            finished = false;
        }
    }
    //Este codigo hay que implementarlo para que al volver al hud o se maten a todos los enemigos pare la musica y reproduzca la de ambiente.
    public void PararMusica(bool parar)
    {
        Debug.Log("Implementar Codigo de parada de musica");
    }
}
