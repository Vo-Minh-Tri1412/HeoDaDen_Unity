using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Trade;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode.UiTrade
{
    public sealed class VendorContractTests
    {
        [Test]
        public void VendorAssetsExposeAnAuthoredCurrencyAndPrice()
        {
            var table = ScriptableObject.CreateInstance<VendorPriceTable>();
            var profile = ScriptableObject.CreateInstance<AgentVendorProfile>();
            try
            {
                Assert.That(table.CurrencyItemId, Is.Null.Or.Empty);
                Assert.That(profile.MaximumAttitude, Is.EqualTo(AgentAttitude.Attentive));

                var serializedTable = new SerializedObject(table);
                serializedTable.FindProperty("currencyItemId").stringValue = "test.currency";
                var prices = serializedTable.FindProperty("prices");
                prices.arraySize = 1;
                var row = prices.GetArrayElementAtIndex(0);
                row.FindPropertyRelative("itemId").stringValue = "test.goods";
                row.FindPropertyRelative("direction").enumValueIndex = (int)TradeDirection.SellToVendor;
                row.FindPropertyRelative("unitPrice").intValue = 7;
                serializedTable.ApplyModifiedPropertiesWithoutUndo();

                var serializedProfile = new SerializedObject(profile);
                serializedProfile.FindProperty("priceTable").objectReferenceValue = table;
                serializedProfile.ApplyModifiedPropertiesWithoutUndo();

                Assert.That(profile.PriceTable.CurrencyItemId, Is.EqualTo("test.currency"));
                Assert.That(profile.PriceTable.Prices[0].ItemId, Is.EqualTo("test.goods"));
                Assert.That(profile.PriceTable.Prices[0].Direction, Is.EqualTo(TradeDirection.SellToVendor));
                Assert.That(profile.PriceTable.Prices[0].UnitPrice, Is.EqualTo(7));
            }
            finally
            {
                Object.DestroyImmediate(profile);
                Object.DestroyImmediate(table);
            }
        }
    }
}
