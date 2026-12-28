using UnityEngine;
using Arixu.Data;

namespace Arixu.Core
{
    /// <summary>
    /// Gestiona el desbloqueo persistente de estilos/vestimentas de ImArixu usando el banco
    /// de billetes ($) guardado en PlayerPrefs.
    /// </summary>
    public static class SkinUnlockManager
    {
        private const string UnlockKeyPrefix = "Arixu_SkinUnlocked_";

        public static int GetBankBills()
        {
            if (GameManager.Instance != null)
            {
                return GameManager.Instance.TotalBankBills;
            }
            return PlayerPrefs.GetInt(GameTagsAndLayers.PrefTotalBills, 0);
        }

        public static bool IsSkinUnlocked(CharacterSkinConfig skin)
        {
            if (skin == null) return false;
            if (skin.unlockCostBills <= 0) return true;

            string key = UnlockKeyPrefix + skin.skinId;
            return PlayerPrefs.GetInt(key, 0) == 1;
        }

        public static bool TryUnlockSkin(CharacterSkinConfig skin, out int missingBills)
        {
            missingBills = 0;
            if (skin == null) return false;
            if (IsSkinUnlocked(skin)) return true;

            int bank = GetBankBills();
            int cost = Mathf.Max(0, skin.unlockCostBills);

            if (bank < cost)
            {
                missingBills = cost - bank;
                return false;
            }

            if (GameManager.Instance != null)
            {
                if (!GameManager.Instance.TrySpendBills(cost))
                {
                    missingBills = Mathf.Max(0, cost - GameManager.Instance.TotalBankBills);
                    return false;
                }
            }
            else
            {
                int remaining = Mathf.Max(0, bank - cost);
                PlayerPrefs.SetInt(GameTagsAndLayers.PrefTotalBills, remaining);
            }

            PlayerPrefs.SetInt(UnlockKeyPrefix + skin.skinId, 1);
            PlayerPrefs.Save();
            return true;
        }
    }
}
