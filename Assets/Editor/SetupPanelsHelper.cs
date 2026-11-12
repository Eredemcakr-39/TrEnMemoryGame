using UnityEngine;
using UnityEditor;
using UnityEngine.UI;

public class SetupPanelsHelper
{
    [MenuItem("TrEnMemory/1 - Kart Raflarini Sahneye Olustur")]
    public static void CreatePanels()
    {
        GameManager gm = Object.FindObjectOfType<GameManager>();
        if (gm == null)
        {
            Debug.LogError("GameManager sahnede bulunamadı!");
            return;
        }

        Transform gridContainer = gm.gridContainer;
        if (gridContainer == null)
        {
            Debug.LogError("GameManager'da gridContainer atalı değil!");
            return;
        }

        // Layout groupları kaldır (Serbest hareket için)
        VerticalLayoutGroup vlg = gridContainer.GetComponent<VerticalLayoutGroup>();
        if (vlg != null) Object.DestroyImmediate(vlg);
        
        HorizontalLayoutGroup hlg = gridContainer.GetComponent<HorizontalLayoutGroup>();
        if (hlg != null) Object.DestroyImmediate(hlg);

        GridLayoutGroup glg = gridContainer.GetComponent<GridLayoutGroup>();
        if (glg != null) Object.DestroyImmediate(glg);

        // GridContainer'ın boyutunu ve konumunu kullanıcının istediği gibi yap
        RectTransform gRT = gridContainer.GetComponent<RectTransform>();
        gRT.anchorMin = new Vector2(0.5f, 0.5f);
        gRT.anchorMax = new Vector2(0.5f, 0.5f);
        gRT.pivot = new Vector2(0.5f, 0.5f);
        gRT.anchoredPosition = new Vector2(0, -85f);
        gRT.sizeDelta = new Vector2(1100f, 1300f);

        // Eski panelleri sil
        for (int i = gridContainer.childCount - 1; i >= 0; i--)
        {
            Transform child = gridContainer.GetChild(i);
            if (child.name.StartsWith("CardRowPanel"))
            {
                Object.DestroyImmediate(child.gameObject);
            }
        }

        // 4 yeni panel oluştur
        gm.rowPanels = new Transform[4];
        float panelHeight = 1300f / 4f;

        for (int i = 0; i < 4; i++)
        {
            GameObject panelObj = new GameObject("CardRowPanel_" + i, typeof(RectTransform), typeof(Image));
            panelObj.transform.SetParent(gridContainer, false);
            
            RectTransform pRT = panelObj.GetComponent<RectTransform>();
            pRT.anchorMin = new Vector2(0, 1); // Sol Üst
            pRT.anchorMax = new Vector2(1, 1); // Sağ Üst
            pRT.pivot = new Vector2(0.5f, 1);  // Üst Orta
            
            // Panellerin default boyutu ve yerleşimi
            pRT.sizeDelta = new Vector2(0, panelHeight - 20f); 
            pRT.anchoredPosition = new Vector2(0, -(i * panelHeight) - 10f); 

            Image img = panelObj.GetComponent<Image>();
            if (gm.panelSprite != null)
            {
                img.sprite = gm.panelSprite;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }
            else
            {
                img.color = new Color(0.15f, 0.15f, 0.15f, 0.85f);
            }

            GridLayoutGroup panelGrid = panelObj.AddComponent<GridLayoutGroup>();
            panelGrid.childAlignment = TextAnchor.MiddleCenter;
            
            gm.rowPanels[i] = panelObj.transform;
        }

        EditorUtility.SetDirty(gm);
        
        Debug.Log("✅ [BİLGİ] 4 Adet Raf (Panel) başarıyla sahneye eklendi ve GameManager'a bağlandı. Artık onları serbestçe boyutlandırıp konumlandırabilirsiniz!");
    }
}
