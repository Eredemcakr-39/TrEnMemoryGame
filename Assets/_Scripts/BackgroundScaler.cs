using UnityEngine;

public class BackgroundScaler : MonoBehaviour
{
    // Bu scripti BackgroundImage objesine takacaðýz.
    void Start()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr == null) return;

        // Ekranýn dünya koordinatlarýndaki yüksekliðini bul
        float worldScreenHeight = Camera.main.orthographicSize * 2;

        // Ekranýn dünya koordinatlarýndaki geniþliðini bul (En boy oranýna göre)
        float worldScreenWidth = worldScreenHeight / Screen.height * Screen.width;

        // Görselin kendi boyutlarýný al
        float spriteWidth = sr.sprite.bounds.size.x;
        float spriteHeight = sr.sprite.bounds.size.y;

        // Ne kadar büyütmemiz gerektiðini hesapla (Hem en hem boya sýðacak þekilde - "Cover" mantýðý)
        float scaleX = worldScreenWidth / spriteWidth;
        float scaleY = worldScreenHeight / spriteHeight;

        // Hangi oran daha büyükse onu baz al ki boþluk kalmasýn
        float finalScale = Mathf.Max(scaleX, scaleY);

        // Büyüklüðü uygula
        transform.localScale = new Vector3(finalScale, finalScale, 1);
    }
}