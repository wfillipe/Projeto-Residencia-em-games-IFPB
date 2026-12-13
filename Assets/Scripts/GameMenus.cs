using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public sealed class GameMenus : MonoBehaviour
{
    private static readonly int Dead = Animator.StringToHash("Dead");

    [SerializeField] private Health playerHealth;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject deathPanel;
    [SerializeField] private GameObject pauseSelection;
    [SerializeField] private GameObject deathSelection;

    [Header("Áudios do menu")]
    [SerializeField] private AudioSource menuMusicSource;
    [SerializeField] private AudioClip menuMusicAudio;
    [SerializeField] private AudioClip buttonClickAudio;

    [Header("Desfecho da arena")]
    [SerializeField] private Health bossHealth;
    [SerializeField] private GameObject bossExit;
    [SerializeField] private string victoryMessage = "Você sobreviveu, por enquanto...";
    [SerializeField] private CanvasGroup endingPanel;
    [SerializeField] private Text endingMessage;
    [SerializeField] private Text deathTitle;
    [SerializeField, Min(0f)] private float endingFadeDuration = 0.9f;
    [SerializeField, Min(0f)] private float endingHoldDuration = 2f;

    [SerializeField] private Text volumeLabel;
    [SerializeField] private Text objectives;
    [SerializeField] private string initialObjective;

    private const string VolumeKey = "Milthrill.MasterVolume";
    private static GameMenus current;
    private float objectiveUntil;
    private float nextMiningHint;
    private bool returnHintShown;
    [SerializeField] private MerchantShop shop;
    [SerializeField] private InventoryMenu inventory;

    private Animator playerAnimator;
    private bool ending;
    private bool dying;
    private bool changingScene;

    private void Awake()
    {
        Time.timeScale = 1f;
        current = this;
        ApplyVolume(PlayerPrefs.GetFloat(VolumeKey, 1f));
        if (playerHealth != null)
            playerAnimator = playerHealth.GetComponent<Animator>();

        if (menuMusicSource != null)
        {
            if (menuMusicAudio != null)
                menuMusicSource.clip = menuMusicAudio;
            menuMusicSource.loop = true;
            menuMusicSource.volume = 0.35f;
            menuMusicSource.Play();
        }
    }

    private void Start()
    {
        if (inventory == null)
            inventory = FindAnyObjectByType<InventoryMenu>(FindObjectsInactive.Include);

        if (!string.IsNullOrEmpty(initialObjective))
        {
            bool shouldReturn = initialObjective.Contains("{0}") && HasUpgradeMaterials();
            returnHintShown = shouldReturn;
            ShowObjective(shouldReturn ? "Volte ao pilar para melhorar a picareta." : initialObjective.Replace("{0}", RequiredOreCount().ToString()));
        }
    }

    public void LowerVolume() => ChangeVolume(-0.1f);
    public void RaiseVolume() => ChangeVolume(0.1f);
    public void Quit() => Application.Quit();

    private void ChangeVolume(float delta)
    {
        ApplyVolume(AudioListener.volume + delta);
        PlayerPrefs.SetFloat(VolumeKey, AudioListener.volume);
        PlayerPrefs.Save();
    }

    private void ApplyVolume(float value)
    {
        AudioListener.volume = Mathf.Clamp01(value);
        if (volumeLabel != null)
            volumeLabel.text = $"Volume: {Mathf.RoundToInt(AudioListener.volume * 100)}%";
    }

    internal static void Announce(string message) => current?.ShowObjective(message);

    internal static void ShowMiningHint(int requiredTier)
    {
        if (current == null || Time.unscaledTime < current.nextMiningHint)
            return;

        current.nextMiningHint = Time.unscaledTime + 2.5f;
        string pickaxe = requiredTier == 1 ? "inicial" : requiredTier == 2 ? "amarela" : "ciano";
        current.ShowObjective($"Requer a picareta {pickaxe}.");
    }

    private void ShowObjective(string message)
    {
        if (objectives == null)
            return;

        objectives.text = message;
        objectives.gameObject.SetActive(true);
        objectiveUntil = Time.unscaledTime + 4f;
    }

    private bool HasUpgradeMaterials()
    {
        int tier = OreInventory.PickaxeLevel;
        return tier < 3 && OreInventory.CountForTier(tier) >= RequiredOreCount();
    }

    private static int RequiredOreCount() =>
        GameManager.Settings?.OresForUpgrade(OreInventory.PickaxeLevel) ?? 3;

    private void CheckMiningProgress(int _)
    {
        if (returnHintShown || string.IsNullOrEmpty(initialObjective) ||
            !initialObjective.Contains("{0}") || !HasUpgradeMaterials())
            return;

        returnHintShown = true;
        ShowObjective("Volte ao pilar para melhorar a picareta.");
    }

    private void OnEnable()
    {
        if (playerHealth != null)
            playerHealth.Damaged += CheckDeath;
        OreInventory.Changed += CheckMiningProgress;
        if (bossHealth != null)
            bossHealth.Damaged += CheckBossDefeat;
    }

    private void OnDisable()
    {
        if (playerHealth != null)
            playerHealth.Damaged -= CheckDeath;
        OreInventory.Changed -= CheckMiningProgress;
        if (current == this)
            current = null;
        if (bossHealth != null)
            bossHealth.Damaged -= CheckBossDefeat;
    }

    private void Update()
    {
        if (objectives != null)
            objectives.gameObject.SetActive(Time.unscaledTime < objectiveUntil &&
                !dying && !ending && !changingScene &&
                (pausePanel == null || !pausePanel.activeSelf) &&
                (inventory == null || !inventory.IsOpen));

        if (changingScene || ending || SceneFade.Busy)
            return;

        if (dying)
        {
            // Deixa a animação terminar antes de congelar a partida.
            if (!deathPanel.activeSelf && DeathAnimationFinished())
            {
                if (endingPanel != null)
                    StartCoroutine(ShowArenaEnding(false));
                else
                    ShowDeathPanel();
            }
            return;
        }

        if (pausePanel != null && (Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                                   Gamepad.current?.startButton.wasPressedThisFrame == true))
        {
            if (inventory != null && inventory.IsOpen)
                inventory.Close();
            else if (shop != null && shop.IsOpen)
                shop.Close();
            else if (pausePanel.activeSelf)
                Resume();
            else
            {
                pausePanel.SetActive(true);
                Time.timeScale = 0f;
                Select(pauseSelection);
            }
        }
    }

    private void CheckDeath()
    {
        if (playerHealth.IsAlive || dying || ending)
            return;

        dying = true;
        if (inventory != null)
            inventory.Close();
        if (shop != null)
            shop.Close();
        if (pausePanel != null)
            pausePanel.SetActive(false);
        Time.timeScale = 1f;
        if (playerAnimator != null)
            playerAnimator.SetBool(Dead, true);
    }

    private void CheckBossDefeat()
    {
        if (bossHealth.IsAlive || dying || ending || !playerHealth.IsAlive)
            return;

        if (bossExit != null)
        {
            bossExit.SetActive(true);
            ShowObjective("Passagem aberta. Siga ao norte para o duelo final.");
            return;
        }

        StartCoroutine(ShowArenaEnding(true));
    }

    private IEnumerator ShowArenaEnding(bool survived)
    {
        ending = true;
        if (survived)
            yield return new WaitForSeconds(0.6f);

        Time.timeScale = 0f;
        endingMessage.text = survived ? victoryMessage : "Continua...";
        endingPanel.alpha = 0f;
        endingPanel.gameObject.SetActive(true);
        for (float elapsed = 0f; elapsed < endingFadeDuration; elapsed += Time.unscaledDeltaTime)
        {
            endingPanel.alpha = elapsed / endingFadeDuration;
            yield return null;
        }

        endingPanel.alpha = 1f;
        yield return new WaitForSecondsRealtime(endingHoldDuration);
        endingPanel.gameObject.SetActive(false);
        if (survived && deathTitle != null)
            deathTitle.text = "Você sobreviveu";
        ShowDeathPanel();
    }

    private void ShowDeathPanel()
    {
        Time.timeScale = 0f;
        deathPanel.SetActive(true);
        Select(deathSelection);
    }

    private bool DeathAnimationFinished()
    {
        if (playerAnimator == null || !playerAnimator.isActiveAndEnabled)
            return true;

        AnimatorStateInfo state = playerAnimator.GetCurrentAnimatorStateInfo(0);
        return state.IsTag("Death") && state.normalizedTime >= 1f;
    }

    public void Resume()
    {
        if (dying || ending || changingScene || pausePanel == null)
            return;

        pausePanel.SetActive(false);
        Time.timeScale = 1f;
        Select(null);
    }

    public void Play() => Load("Assets/Scenes/Primeira cena.unity");
    public void Restart() => Load(SceneManager.GetActiveScene().path, resetProgress: false);
    public void MainMenu() => Load("Assets/Scenes/MainMenu.unity");

    private void Load(string scenePath, bool resetProgress = true)
    {
        if (changingScene)
            return;

        int sceneIndex = SceneUtility.GetBuildIndexByScenePath(scenePath);
        if (sceneIndex < 0)
        {
            Debug.LogError($"A cena {scenePath} precisa estar na lista de cenas do build.", this);
            return;
        }

        changingScene = true;
        if (resetProgress)
        {
            OreInventory.Reset();
            PlayerUpgrades.Reset();
        }
        Time.timeScale = 1f;
        if (buttonClickAudio != null)
        {
            PlayButtonClick();
            StartCoroutine(LoadAfterButtonClick(sceneIndex));
        }
        else
            SceneManager.LoadScene(sceneIndex);
    }

    private void PlayButtonClick()
    {
        if (menuMusicSource != null)
            menuMusicSource.Stop();

        Vector3 position = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
        AudioSource.PlayClipAtPoint(buttonClickAudio, position);
    }

    private IEnumerator LoadAfterButtonClick(int sceneIndex)
    {
        yield return new WaitForSecondsRealtime(Mathf.Min(buttonClickAudio.length, 0.2f));
        SceneManager.LoadScene(sceneIndex);
    }

    private static void Select(GameObject button)
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(button);
    }
}
