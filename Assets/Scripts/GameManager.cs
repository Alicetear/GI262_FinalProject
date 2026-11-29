using System;
using UnityEngine;

public enum CurrencyType
{
    Cash,
    Scrap,
    Rations
}

public enum GameState
{
    NightDefense,
    MorningShop,
    GameOver,
    Victory
}

public class GameManager : MonoBehaviour
{
    private static bool isQuitting = false;
    private static GameManager instance;

    public static GameManager Instance
    {
        get
        {
            if (isQuitting) return null;

            if (instance == null)
            {
                instance = FindAnyObjectByType<GameManager>();
                if (instance == null)
                {
                    GameObject go = new GameObject("GameManager (Auto)");
                    instance = go.AddComponent<GameManager>();
                    DontDestroyOnLoad(go);
                }
            }
            return instance;
        }
    }

    [Header("Currency Balances")]
    [SerializeField] private int cash = 9999;     // Used to buy and upgrade weapons.
    [SerializeField] private int scrap = 9999;    // Used to repair and reinforce the barricade.
    [SerializeField] private int rations = 9999;  // Used to recruit companions.

    [Header("Score and Night")]
    [SerializeField] private int score = 0;
    [SerializeField] private int currentNight = 1;

    [Header("Game State")]
    public GameState currentState = GameState.NightDefense;

    public event Action OnCurrencyChanged;
    public event Action<int> OnScoreChanged;

    public int Cash => cash;
    public int Scrap => scrap;
    public int Rations => rations;
    public int Score => score;
    public int CurrentNight => currentNight;

    private int startingCash, startingScrap, startingRations;
    public void ResetForNewRun() => RestoreBalances(startingCash, startingScrap, startingRations, 0);
    public void RestoreBalances(int newCash, int newScrap, int newRations, int newScore)
    {
        cash = newCash; scrap = newScrap; rations = newRations; score = newScore;
        OnCurrencyChanged?.Invoke();
        OnScoreChanged?.Invoke(score);
    }

    private void Awake()
    {
        isQuitting = false;

        if (instance == null || instance == this)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);

            // ตั้งค่าทรัพยากร 9999 สำหรับทดสอบระบบ
            if (currentNight <= 1)
            {
                cash = 9999;
                scrap = 9999;
                rations = 9999;
            }
            startingCash = 9999; startingScrap = 9999; startingRations = 9999;
        }
        else if (instance != this)
        {
            Destroy(gameObject);
        }
    }

    private void OnApplicationQuit()
    {
        isQuitting = true;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    public void AddCurrency(CurrencyType type, int amount)
    {
        if (amount <= 0) return;

        switch (type)
        {
            case CurrencyType.Cash:
                cash += amount;
                break;
            case CurrencyType.Scrap:
                scrap += amount;
                break;
            case CurrencyType.Rations:
                rations += amount;
                break;
        }

        Debug.Log($"Gained {amount} {type}. Cash: {cash}, Scrap: {scrap}, Rations: {rations}.");
        OnCurrencyChanged?.Invoke();
    }

    public bool SpendCurrency(CurrencyType type, int amount)
    {
        if (amount < 0) return false;

        switch (type)
        {
            case CurrencyType.Cash:
                if (cash >= amount)
                {
                    cash -= amount;
                    OnCurrencyChanged?.Invoke();
                    return true;
                }
                break;

            case CurrencyType.Scrap:
                if (scrap >= amount)
                {
                    scrap -= amount;
                    OnCurrencyChanged?.Invoke();
                    return true;
                }
                break;

            case CurrencyType.Rations:
                if (rations >= amount)
                {
                    rations -= amount;
                    OnCurrencyChanged?.Invoke();
                    return true;
                }
                break;
        }

        Debug.LogWarning($"Insufficient {type}. Required: {amount}.");
        return false;
    }

    public void AddScore(int amount)
    {
        score += amount;
        OnScoreChanged?.Invoke(score);
    }

    public void SetCurrentNight(int night)
    {
        currentNight = night;
    }

    public void SetGameState(GameState newState)
    {
        currentState = newState;
    }

    public void TriggerGameOver()
    {
        currentState = GameState.GameOver;
        RunCheckpoint.Clear();
        Debug.Log("GameManager: Game Over!");
    }

    public void TriggerVictory()
    {
        currentState = GameState.Victory;
        RunCheckpoint.Clear();
        Debug.Log("GameManager: Victory!");
    }
}

