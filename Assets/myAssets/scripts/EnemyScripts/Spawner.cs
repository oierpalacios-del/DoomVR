using Unity.XR.CoreUtils;
using UnityEngine;

public class Spawner : MonoBehaviour
{
    [SerializeField] private EnemyData[] enemy;
    int limite = 10;
    int actual = 0;
    float spawnCooldown = 10f;
    float spawnCooldownTimer;
    public GameObject bulletPrefab;
    void Start()
    {
        spawnCooldownTimer = spawnCooldown;
    }
    private void Update()
    {
        if(spawnCooldownTimer > 0)
        {
            spawnCooldownTimer -= Time.deltaTime;
        }
        if(actual < limite)
        {
            if(spawnCooldownTimer <= 0)
            {
                int seleccion = Random.Range(0, enemy.Length);
                Debug.Log($"Indice: {seleccion}, objeto: {enemy[seleccion].nombreEnemigo}");
                if (enemy[seleccion].prefab != null)
                {
                    GameObject Instance = Instantiate(enemy[seleccion].prefab, transform);
                    Instance.GetComponent<EnemyBehaivor>().enemyData = enemy[seleccion];
                    Instance.GetComponent<EnemyBehaivor>().SetSpawner(this);
                    if (enemy[seleccion].dispara)
                    {
                        Instance.GetComponent<EnemyBehaivor>().SetBulletPrefab(bulletPrefab);
                        Instance.GetComponent<EnemyBehaivor>().SetSalidaPistola(enemy[seleccion].prefab.transform.GetChild(0).gameObject.transform);
                    }
                    actual++;
                    spawnCooldownTimer = spawnCooldown;
                }
            }
        }
    }
    public void Despawn()
    {
        actual--;
    }
}
