using UnityEngine;

public class StatsManager : MonoBehaviour
{
    public static StatsManager Instance;
    public PlayerHealth player;
    [Header("Combat Stats")]
    public int damageMin;
    public int damageMax;
    public int bulletMax;
    public int bulletActual;

    [Header("Movement Stats")]
    public float speed;
    public int stamina;
    public int staminalimit;
    public float jumpSpeed;

    [Header("Health Stats")]
    public int maxHealth;
    public int currentHealth;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }
    void Start()
    {
        damageMin = 1;
        damageMax = 3;
        maxHealth = 100;
        staminalimit = 120;
        currentHealth = maxHealth;
        speed = 2;
        jumpSpeed = 5;
        bulletMax = 100;
        bulletActual = bulletMax;
        stamina = staminalimit;
    }
    public void ChangeStamina(int amount)
    {
        if(stamina + amount <= staminalimit)
        {
            stamina += amount;
        }
    }
    public void ChangeBulletAmount(int amount)
    {
        if (bulletActual + amount <= bulletMax)
        {
            bulletActual += amount;
        }
    }
    public void UpdateJumpSpeed(float amount)
    {
        jumpSpeed += amount;
    }
    public void UpdateBulletMax(int amount)
    {
        bulletMax += amount;
    }
    public void UpdateBulletActual(int amount)
    {
        bulletActual += amount;
    }
    public void UpdateCurrentHealth(int amount)
    {
        player.ChangeHealth(amount);
    }
    public void UpdateMaxHealth(int amount)
    {
        maxHealth += amount;
    }
    public void UpdateSpeed(float amount)
    {
        speed += amount;
    }
    public void UpdateMeeleMaxDamage(int amount)
    {
        damageMax += amount;
    }
    public void UpdateMeeleMinDamage(int amount)
    {
        damageMin += amount;
    }
}
