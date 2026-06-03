using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;
using TMPro;

public class IAPPriceDisplayManager : MonoBehaviour
{
    [System.Serializable]
    public class IAPPriceItem
    {
        public string productId;              // ID trong IAP Catalog / Play Console
        public TextMeshProUGUI priceText;     // Text hiển thị giá
    }

    [Header("Danh sách sản phẩm cần hiển thị giá")]
    public List<IAPPriceItem> priceItems = new();

    private void Start()
    {
        StartCoroutine(WaitForIAPInitAndUpdate());
    }

    private System.Collections.IEnumerator WaitForIAPInitAndUpdate()
    {
        // Chờ hệ thống IAP khởi tạo xong
        while (CodelessIAPStoreListener.Instance == null ||
               !CodelessIAPStoreListener.Instance.IsInitialized())
        {
            yield return null;
        }

        UpdateAllPrices();
    }

    private void UpdateAllPrices()
    {
        foreach (var item in priceItems)
        {
            var product = CodelessIAPStoreListener.Instance.GetProduct(item.productId);
            if (product != null && product.availableToPurchase)
            {
                string localizedPrice = product.metadata.localizedPriceString;
                item.priceText.text = localizedPrice;
                Debug.Log($"[IAP] {product.definition.id} price: {localizedPrice}");
            }
            else
            {
                //item.priceText.text = "...";
                Debug.LogWarning($"[IAP] Product {item.productId} not ready");
            }
        }
    }
}
