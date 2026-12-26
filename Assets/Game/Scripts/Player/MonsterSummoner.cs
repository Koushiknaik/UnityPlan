
using System;
using System.Collections.Generic;
using UnityEngine;

public class MonsterSummoner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MonsterParty monsterParty;
    [SerializeField] private Transform player;
    [SerializeField]
    private PlayerInventory playerInventory;

    [SerializeField]
    private MonsterCollection monsterCollection;
    private readonly CompanionController[] summoned =
        new CompanionController[MonsterParty.MaxPartySize];

    public event Action OnSummonChanged;

    [Header("Level Up Effects")]
    [SerializeField] private GameObject levelUpVFXPrefab;

    [SerializeField]
    private Vector3 levelUpVFXOffset =
        Vector3.zero;

    [SerializeField] private DamagePopup levelUpPopupPrefab;

    [SerializeField]
    private Vector3 levelUpTextOffset =
        new Vector3(0f, 1.5f, 0f);
    private void Awake()
    {
        if (monsterParty == null)
            monsterParty = GetComponent<MonsterParty>();

        if (player == null)
            player = transform;

        if (playerInventory == null)
            playerInventory =
                GetComponent<PlayerInventory>();

        if (monsterCollection == null)
            monsterCollection =
                GetComponent<MonsterCollection>();
    }
    private void OnEnable()
    {
        if (monsterParty != null)
        {
            monsterParty.OnPartyChanged +=
                HandlePartyChanged;
        }
    }
    private bool HasValidCardData(MonsterData data)
    {
        if (data == null ||
            data.monsterCardItem == null ||
            data.monsterCardPrefab == null)
            return false;

        ItemData card = data.monsterCardItem;

        if (card.itemType != ItemType.MonsterCard ||
            card.monsterData != data)
            return false;

        ItemPickup pickup =
            data.monsterCardPrefab
                .GetComponent<ItemPickup>();

        if (pickup == null ||
            pickup.Item != card ||
            pickup.Amount != 1)
            return false;

        return true;
    }
    private void OnDisable()
    {
        if (monsterParty != null)
        {
            monsterParty.OnPartyChanged -=
                HandlePartyChanged;
        }

        RecallAll();
    }

    public bool IsSummoned(int index)
    {
        if (!IsValidIndex(index))
            return false;

        return summoned[index] != null;
    }

    public void ToggleSummon(int index)
    {
        if (!IsValidIndex(index))
            return;

        if (IsSummoned(index))
            RecallMonster(index);
        else
            SummonMonster(index);
    }

    public void SummonMonster(int index)
    {
        SummonMonsterInternal(index, null);
    }

    private void SummonMonsterInternal(
        int index,
        Vector3? restorePosition)
    {
        if (!IsValidIndex(index) ||
            monsterParty == null ||
            IsSummoned(index))
            return;

        OwnedMonster monster =
            monsterParty.GetMonster(index);

        if (monster == null ||
            monster.monsterData == null)
            return;

        if (monster.isDead ||
            monster.currentHealth <= 0f)
        {
            Debug.Log("Dead monsters cannot be summoned.");
            return;
        }

        if (playerInventory == null ||
            monsterCollection == null ||
            player == null)
        {
            Debug.LogError(
                "Summoning references are missing!"
            );

            return;
        }

        if (!HasValidCardData(monster.monsterData))
        {
            Debug.LogError(
                "Invalid monster card configuration: " +
                monster.nickname
            );

            return;
        }

        GameObject prefab =
            monster.monsterData.companionPrefab;

        if (prefab == null)
        {
            Debug.LogWarning(
                "Companion prefab is missing for " +
                monster.monsterData.monsterName
            );

            return;
        }

        if (prefab.GetComponent<CompanionController>() == null ||
            prefab.GetComponent<CompanionHealth>() == null)
        {
            Debug.LogError(
                "Invalid companion prefab!"
            );

            return;
        }

        Vector2 offset;

        switch (index)
        {
            case 0:
                offset = new Vector2(-1.2f, -1.2f);
                break;

            case 1:
                offset = new Vector2(1.2f, -1.2f);
                break;

            default:
                offset = new Vector2(0f, -2.2f);
                break;
        }

        Vector3 spawnPosition =
            restorePosition ??
            (player.position + (Vector3)offset);

        GameObject instance = Instantiate(
            prefab,
            spawnPosition,
            Quaternion.identity
        );

        CompanionController companion =
            instance.GetComponent<CompanionController>();

        companion.Initialize(
            monster,
            player,
            index
        );

        Physics2D.SyncTransforms();

        bool placementSuccessful =
            restorePosition.HasValue ||
            companion.TryPlaceNearPlayer();

        if (!placementSuccessful)
        {
            instance.SetActive(false);
            Destroy(instance);

            Debug.LogWarning(
                "Not enough space to summon this monster."
            );

            return;
        }

        summoned[index] = companion;
        AudioManager.Instance?.PlaySound(SoundType.MonsterSummon);

        CompanionHealth health =
            instance.GetComponent<CompanionHealth>();

        if (health != null)
        {
            health.OnHealthChanged +=
                NotifyCompanionHealthChanged;

            health.OnDeath +=
                () => HandleCompanionDeath(companion);
        }

        OnSummonChanged?.Invoke();
        // Report successful summon to the quest system.
        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.ReportProgress(
                QuestObjectiveType.SummonMonster,
                monster.monsterData.monsterName,
                1
            );
        }
    }
    public void TeleportSummonedCompanions(
    Transform arrivalPoint)
    {
        if (arrivalPoint == null)
            return;

        for (int i = 0; i < summoned.Length; i++)
        {
            CompanionController companion =
                GetSummonedCompanion(i);

            if (companion == null ||
                companion.IsEvolving)
                continue;

            Vector3 offset = Vector3.zero;

            switch (i)
            {
                case 0:
                    offset = Vector3.zero;
                    break;

                case 1:
                    offset = new Vector3(1.2f, 0f, 0f);
                    break;

                case 2:
                    offset = new Vector3(-1.2f, 0f, 0f);
                    break;
            }

            Vector3 destination =
                arrivalPoint.position + offset;

            Rigidbody2D rb =
                companion.GetComponent<Rigidbody2D>();

            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
                rb.position = destination;
            }

            companion.transform.position = destination;

            Physics2D.SyncTransforms();

            if (!companion.IsPositionFree(destination))
            {
                companion.TryPlaceNearPlayer();
            }
        }
    }
    public CompanionController GetSummonedCompanion(int index)
    {
        if (!IsValidIndex(index))
            return null;

        CompanionController companion = summoned[index];

        if (companion == null ||
            !companion.gameObject.activeInHierarchy ||
            companion.Monster == null ||
            companion.Monster.isDead ||
            companion.Monster.currentHealth <= 0f)
        {
            return null;
        }

        return companion;
    }
    private void SpawnLevelUpEffect(Transform target)
    {
        if (target == null)
            return;

        // Play level-up sound.
        AudioManager.Instance?.PlaySoundAtPosition(
            SoundType.LevelUp,
            target.position
        );


        // Play sprite VFX.
        if (levelUpVFXPrefab != null)
        {
            GameObject effect = Instantiate(
                levelUpVFXPrefab,
                target
            );

            effect.transform.localPosition =
                levelUpVFXOffset;

            effect.transform.localRotation =
                Quaternion.identity;
        }

        // Display floating level-up text.
        if (levelUpPopupPrefab != null)
        {
            DamagePopup popup = Instantiate(
                levelUpPopupPrefab,
                target.position + levelUpTextOffset,
                Quaternion.identity
            );

            popup.SetupLevelUp();
        }
    }
    private void NotifyCompanionHealthChanged()
    {
        OnSummonChanged?.Invoke();
    }
    public List<OwnedMonster> GetActiveMonsters()
    {
        List<OwnedMonster> activeMonsters =
            new List<OwnedMonster>();

        foreach (CompanionController companion in summoned)
        {
            if (companion == null ||
                !companion.gameObject.activeInHierarchy)
                continue;

            OwnedMonster monster = companion.Monster;

            if (monster == null ||
                monster.isDead ||
                monster.currentHealth <= 0)
                continue;

            if (!activeMonsters.Contains(monster))
            {
                activeMonsters.Add(monster);
            }
        }

        return activeMonsters;
    }

    public void RefreshSummonUI()
    {
        OnSummonChanged?.Invoke();
    }
    public bool CanSpawnEvolvedMonster(
    MonsterData evolvedData,
    out string reason)
    {
        reason = "";

        if (evolvedData == null)
        {
            reason = "Evolved monster data is missing!";
            return false;
        }

        if (evolvedData.companionPrefab == null)
        {
            reason = "Evolved companion prefab is missing!";
            return false;
        }

        GameObject prefab = evolvedData.companionPrefab;

        if (!prefab.activeSelf ||
            prefab.GetComponent<CompanionController>() == null ||
            prefab.GetComponent<CompanionHealth>() == null ||
            prefab.GetComponent<Rigidbody2D>() == null)
        {
            reason = "Invalid evolved companion prefab!";
            return false;
        }

        if (!HasValidCardData(evolvedData))
        {
            reason = "Invalid evolved monster card configuration!";
            return false;
        }

        return true;
    }
    public bool ReplaceEvolvedCompanion(
    OwnedMonster monster)
    {
        if (monster == null ||
            monsterParty == null ||
            player == null)
        {
            return false;
        }

        if (!CanSpawnEvolvedMonster(
            monster.monsterData,
            out string reason))
        {
            Debug.LogError(reason);
            return false;
        }

        int index = monsterParty.GetPartyIndex(monster);

        if (!IsValidIndex(index))
            return false;

        CompanionController oldCompanion = summoned[index];

        if (oldCompanion == null ||
            oldCompanion.Monster != monster ||
            oldCompanion.IsEvolving)
        {
            return false;
        }

        Vector3 spawnPosition =
            oldCompanion.transform.position;

        Quaternion spawnRotation =
            oldCompanion.transform.rotation;

        GameObject prefab =
            monster.monsterData.companionPrefab;

        // Temporarily disable the original monster.
        oldCompanion.gameObject.SetActive(false);

        // Create the evolved monster.
        GameObject instance = Instantiate(
            prefab,
            spawnPosition,
            spawnRotation
        );

        CompanionController newCompanion =
            instance.GetComponent<CompanionController>();

        CompanionHealth newHealth =
            instance.GetComponent<CompanionHealth>();

        // Keep the same owned monster and party slot.
        newCompanion.Initialize(
            monster,
            player,
            index
        );

        Physics2D.SyncTransforms();

        // Check whether the evolved monster fits.
        if (!newCompanion.IsPositionFree(spawnPosition))
        {
            if (!newCompanion.TryPlaceNearPlayer())
            {
                instance.SetActive(false);
                Destroy(instance);

                Destroy(oldCompanion.gameObject);
                summoned[index] = null;

                OnSummonChanged?.Invoke();

                Debug.LogWarning(
                    "Evolution completed, but no free spawn " +
                    "position was found. Monster recalled."
                );

                return false;
            }
        }

        // Connect health and death events.
        newHealth.OnHealthChanged +=
            NotifyCompanionHealthChanged;

        newHealth.OnDeath +=
            () => HandleCompanionDeath(newCompanion);

        // Replace the summoned reference.
        summoned[index] = newCompanion;

        // Remove the original monster.
        Destroy(oldCompanion.gameObject);

        OnSummonChanged?.Invoke();

        Debug.Log(
            monster.nickname +
            " evolved companion spawned successfully!"
        );

        return true;
    }

    public List<EvolutionDefenderSaveData>
    CaptureEvolutionDefenders(OwnedMonster evolvingMonster)
    {
        List<EvolutionDefenderSaveData> result =
            new List<EvolutionDefenderSaveData>();

        if (evolvingMonster == null)
            return result;

        foreach (CompanionController companion in summoned)
        {
            if (companion == null ||
                !companion.isActiveAndEnabled)
            {
                continue;
            }

            if (!companion.IsDefendingMonster(evolvingMonster))
                continue;

            EvolutionDefenderSaveData defender =
                companion.CaptureDefenderSaveData();

            if (defender != null)
            {
                result.Add(defender);
            }
        }

        return result;
    }
    private void HandleCompanionDeath(
     CompanionController companion)
    {
        if (companion == null ||
            companion.Monster == null)
            return;
        if (companion.IsEvolving)
            return;
        OwnedMonster monster = companion.Monster;

        if (!monster.isDead ||
            monster.currentHealth > 0f)
            return;

        int summonedIndex = -1;

        for (int i = 0; i < summoned.Length; i++)
        {
            if (summoned[i] == companion)
            {
                summonedIndex = i;
                break;
            }
        }

        // Prevent duplicate death conversion.
        if (summonedIndex < 0)
            return;

        MonsterData data = monster.monsterData;

        if (monsterCollection == null ||
            monsterCollection.GetMonsterByID(
                monster.uniqueID) != monster ||
            !HasValidCardData(data))
        {
            companion.PlayDeathAnimation();

            Debug.LogError(
                "Death conversion failed. " +
                "Check monster collection and card data."
            );

            return;
        }

        Vector3 deathPosition =
            companion.transform.position;

        int partyIndex =
            monsterParty.GetPartyIndex(monster);

        // Detach from summoned slots before party events.
        summoned[summonedIndex] = null;

        float deathDuration =
            companion.PlayDeathAnimation();

        // Remove the monster from the party.
        if (partyIndex >= 0)
        {
            monsterParty.RemoveMonster(partyIndex);
        }

        // Permanently remove the individual monster.
        monsterCollection.RemoveMonster(monster);

        // Convert the monster into its species card.
        ReturnMonsterCard(data, deathPosition);

        // Destroy after death animation finishes.
        Destroy(
            companion.gameObject,
            Mathf.Max(0.05f, deathDuration)
        );

        OnSummonChanged?.Invoke();

        Debug.Log(
            monster.nickname +
            " died and converted into a card."
        );
    }
    private void ReturnMonsterCard(
    MonsterData data,
    Vector3 dropPosition)
    {
        if (playerInventory != null &&
            playerInventory.AddItem(
                data.monsterCardItem, 1))
        {
            Debug.Log(
                data.monsterName +
                " card returned to inventory."
            );

            return;
        }

        // Inventory full: drop the card on the ground.
        Instantiate(
            data.monsterCardPrefab,
            dropPosition,
            Quaternion.identity
        );

        Debug.Log(
            "Inventory full! " +
            data.monsterName +
            " card dropped on the ground."
        );
    }
    public bool CanRecallMonster(OwnedMonster monster)
    {
        if (monster == null ||
            monster.isDead ||
            monster.currentHealth <= 0f)
            return false;

        CompanionController companion =
            GetCompanion(monster);

        return companion != null &&
               companion.isActiveAndEnabled &&
               !companion.IsEvolving;
    }

    public bool TryRecallMonster(OwnedMonster monster)
    {
        if (!CanRecallMonster(monster))
            return false;

        for (int i = 0; i < summoned.Length; i++)
        {
            if (summoned[i] != null &&
                summoned[i].Monster == monster)
            {
                RecallMonster(i);

                SaveManager.Instance?.RequestSave();

                return true;
            }
        }

        return false;
    }
    public void RecallMonster(int index)
    {
        if (!IsValidIndex(index))
            return;

        if (summoned[index] != null)
        {
            if (summoned[index].IsEvolving)
            {
                Debug.Log("Cannot recall an evolving monster!");
                return;
            }

            AudioManager.Instance?.PlaySound(SoundType.MonsterRecall);
            summoned[index].gameObject.SetActive(false);

            Destroy(summoned[index].gameObject);
        }

        summoned[index] = null;

        OnSummonChanged?.Invoke();
    }
    public CompanionController GetCompanion(
    OwnedMonster monster)
    {
        if (monster == null)
            return null;

        foreach (CompanionController companion in summoned)
        {
            if (companion != null &&
                companion.Monster == monster)
            {
                return companion;
            }
        }

        return null;
    }

    public bool IsMonsterEvolving(OwnedMonster monster)
    {
        CompanionController companion =
            GetCompanion(monster);

        return companion != null &&
               companion.IsEvolving;
    }

    public bool HasEvolvingMonster()
    {
        foreach (CompanionController companion in summoned)
        {
            if (companion != null &&
                companion.IsEvolving)
            {
                return true;
            }
        }

        return false;
    }
    public void RecallAll()
    {
        for (int i = 0; i < summoned.Length; i++)
        {
            if (summoned[i] != null)
            {
                summoned[i].gameObject.SetActive(false);

                Destroy(summoned[i].gameObject);
            }

            summoned[i] = null;
        }

        OnSummonChanged?.Invoke();
    }

    private void HandlePartyChanged()
    {
        CompanionController[] updated =
            new CompanionController[summoned.Length];

        foreach (CompanionController companion in summoned)
        {
            if (companion == null)
                continue;

            int newIndex = monsterParty.GetPartyIndex(
                companion.Monster
            );

            if (newIndex < 0)
            {
                companion.gameObject.SetActive(false);

                Destroy(companion.gameObject);
            }
            else
            {
                companion.SetPartyIndex(newIndex);

                updated[newIndex] = companion;
            }
        }

        for (int i = 0; i < summoned.Length; i++)
            summoned[i] = updated[i];

        OnSummonChanged?.Invoke();
    }

    private bool IsValidIndex(int index)
    {
        return index >= 0 &&
            index < MonsterParty.MaxPartySize;
    }

    public void PlayPlayerLevelUpEffect()
    {
        SpawnLevelUpEffect(player);
    }

    public void PlayMonsterLevelUpEffect(
        OwnedMonster monster)
    {
        foreach (CompanionController companion in summoned)
        {
            if (companion == null ||
                !companion.gameObject.activeInHierarchy)
                continue;

            if (companion.Monster == monster)
            {
                SpawnLevelUpEffect(companion.transform);
                return;
            }
        }
    }
    public bool[] CaptureSummonedState()
    {
        bool[] result =
            new bool[MonsterParty.MaxPartySize];

        for (int i = 0; i < result.Length; i++)
        {
            result[i] =
                GetSummonedCompanion(i) != null;
        }

        return result;
    }
    public void RestoreSummonedState(
       bool[] savedSlots,
       EvolutionSystemSaveData evolutionData = null)
    {
        if (savedSlots == null ||
            savedSlots.Length != MonsterParty.MaxPartySize)
        {
            throw new Exception(
                "Invalid summoned monster save data."
            );
        }

        RecallAll();

        Dictionary<string, Vector3> restorePositions =
            new Dictionary<string, Vector3>();

        if (evolutionData != null &&
            evolutionData.activeEvolutions != null)
        {
            foreach (EvolutionSessionSaveData session
                     in evolutionData.activeEvolutions)
            {
                restorePositions[session.monsterUniqueID] =
                    session.evolutionPosition;

                if (session.defenders == null)
                    continue;

                foreach (EvolutionDefenderSaveData defender
                         in session.defenders)
                {
                    if (defender == null)
                        continue;

                    restorePositions[defender.monsterUniqueID] =
                        defender.position;
                }
            }
        }

        for (int i = 0; i < savedSlots.Length; i++)
        {
            if (!savedSlots[i])
                continue;

            OwnedMonster monster =
                monsterParty.GetMonster(i);

            if (monster == null ||
                monster.isDead ||
                monster.currentHealth <= 0f)
            {
                continue;
            }

            if (restorePositions.TryGetValue(
                monster.uniqueID,
                out Vector3 position))
            {
                SummonMonsterInternal(i, position);

                if (GetSummonedCompanion(i) == null)
                {
                    throw new Exception(
                        "Failed to restore evolution companion: " +
                        monster.nickname
                    );
                }

                Debug.Log(
                    "[Summon Restore] " +
                    monster.nickname +
                    " restored at " + position
                );
            }
            else
            {
                SummonMonster(i);
            }
        }

        OnSummonChanged?.Invoke();
    }
}

