#pragma warning disable 0649, 0169
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Flipora.UI.Home
{
    /// <summary>
    /// Displays a currency indicator (Gold or Gems) with an optional buy '+' button.
    /// Supports dynamic compact formatting for large currency balances.
    /// </summary>
    public class CurrencyPillView : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] internal TextMeshProUGUI _amountText;
        [SerializeField] internal Image _currencyIcon;
        [SerializeField] internal Button _buyButton;

        public Button BuyButton => _buyButton;

        public void SetAmount(int amount)
        {
            if (_amountText == null) return;

            if (amount >= 1_000_000)
            {
                _amountText.text = $"{(amount / 1_000_000f):0.##}M";
            }
            else if (amount >= 100_000)
            {
                _amountText.text = $"{(amount / 1_000f):0.#}K";
            }
            else
            {
                _amountText.text = $"{amount:N0}";
            }
        }
    }
}
