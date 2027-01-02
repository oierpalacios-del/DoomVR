using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public bool dead;
    [SerializeField] private UIUpdater uiUpdater;
    public void ChangeHealth(int amount)
    {
        StatsManager.Instance.currentHealth += amount;
        if (StatsManager.Instance.currentHealth >= StatsManager.Instance.maxHealth)
        {
            StatsManager.Instance.currentHealth = StatsManager.Instance.maxHealth;
        }
        if (StatsManager.Instance.currentHealth <= 0)
        {
            dead = true;
            SFXManager.Play2D(SFXTipo.MuerteJugador, 1f, 0f);
            gameObject.SetActive(false);
        }
        else if (amount < 0)
        {
            SFXManager.Play2D(SFXTipo.DanoJugador, 0.9f);
        }
        else if (amount > 0)
        {
            SFXManager.Play2D(SFXTipo.LootPickup, 0.8f);
        }
        uiUpdater.UpdateVida(StatsManager.Instance.currentHealth, StatsManager.Instance.maxHealth);
    }
    public bool IsDead()
    {
        return dead;
    }
    void Start()
    {
        dead = false;
    }
}
