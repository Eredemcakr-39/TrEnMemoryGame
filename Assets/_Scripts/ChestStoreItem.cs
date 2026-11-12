using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class ChestStoreItem : MonoBehaviour
{
    public int chestIndex;
    public int price;
    
    public void BuyChest()
    {
        int currentGold = PlayerPrefs.GetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("TotalGold"), 100);
        if (currentGold >= price)
        {
            currentGold -= price;
            PlayerPrefs.SetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("TotalGold"), currentGold);
            PlayerPrefs.Save();
            
            // MenuManager'daki altin gostergesini guncelle
            var menuManager = FindObjectOfType<MenuManager>();
            if (menuManager != null)
            {
                // Force Update by reloading gold indirectly or invoking if possible.
                // Since UpdateGoldUI is private, we can use reflection.
                var method = menuManager.GetType().GetMethod("LoadGold", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (method != null) method.Invoke(menuManager, null);
                
                var updateMethod = menuManager.GetType().GetMethod("UpdateGoldUI", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (updateMethod != null) updateMethod.Invoke(menuManager, null);
            }
            
            Debug.Log("Sandik " + chestIndex + " satin alindi! Kalan altin: " + currentGold);
        }
        else
        {
            Debug.Log("Yeterli altin yok! Gereken: " + price);
        }
    }
}
