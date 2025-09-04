using Microsoft.AspNetCore.Http;
using Newtonsoft.Json;
using System.Collections.Generic;
using SmartInventorySystem.Models.ViewModels;

namespace SmartInventorySystem.Helpers
{
    public static class SessionExtensions
    {
        public static void SetCart(this ISession session, List<CartItem> cart)
        {
            var json = JsonConvert.SerializeObject(cart);
            session.SetString("Cart", json);
        }

        public static List<CartItem> GetCart(this ISession session)
        {
            var json = session.GetString("Cart");
            if (string.IsNullOrEmpty(json))
                return new List<CartItem>();

            return JsonConvert.DeserializeObject<List<CartItem>>(json);
        }
    }
}