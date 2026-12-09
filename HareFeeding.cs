using System;
using HarmonyLib;
using UnityEngine;

namespace TameRabbits
{
    internal sealed class HareFeeding : MonoBehaviour
    {
        private const float SearchRange = 10f;
        private const float EatRange = 1f;
        private const float SearchInterval = 2f;

        private static readonly Func<BaseAI, Vector3, bool> HavePath =
            AccessTools.MethodDelegate<Func<BaseAI, Vector3, bool>>(AccessTools.Method(typeof(BaseAI), "HavePath"));
        private static readonly Func<BaseAI, float, Vector3, float, bool, bool> MoveTo =
            AccessTools.MethodDelegate<Func<BaseAI, float, Vector3, float, bool, bool>>(
                AccessTools.Method(typeof(BaseAI), "MoveTo"));
        private static readonly Action<Tameable, ItemDrop> OnConsumedItem =
            AccessTools.MethodDelegate<Action<Tameable, ItemDrop>>(
                AccessTools.Method(typeof(Tameable), "OnConsumedItem"));

        [SerializeField] private string foodName;
        private Tameable tameable;
        private ItemDrop food;
        private ZNetView foodView;
        private float nextSearch;

        internal void SetFood(ItemDrop carrot)
        {
            foodName = carrot.m_itemData.m_shared.m_name;
        }

        private void Awake()
        {
            tameable = GetComponent<Tameable>();
        }

        private bool TryFeed(AnimalAI ai, float dt)
        {
            if (ai.IsAlerted() || !tameable.IsHungry())
                return false;

            if (Time.time >= nextSearch)
            {
                nextSearch = Time.time + SearchInterval;
                FindFood(ai);
            }

            if (!food || !foodView || !foodView.IsValid())
                return false;

            if (MoveTo(ai, dt, food.transform.position, EatRange, false) && food.RemoveOne())
            {
                OnConsumedItem(tameable, food);
                food = null;
                foodView = null;
            }

            return true;
        }

        private void FindFood(AnimalAI ai)
        {
            food = null;
            foodView = null;
            Vector3 position = transform.position;
            float closest = SearchRange * SearchRange;
            foreach (Collider collider in Physics.OverlapSphere(position, SearchRange, LayerMask.GetMask("item")))
            {
                Rigidbody body = collider.attachedRigidbody;
                if (!body || !body.TryGetComponent(out ItemDrop item) || item.m_itemData.m_shared.m_name != foodName ||
                    !item.TryGetComponent(out ZNetView view) || !view.IsValid())
                    continue;

                Vector3 target = item.transform.position;
                float distance = (target - position).sqrMagnitude;
                if (distance > closest || !HavePath(ai, target))
                    continue;

                food = item;
                foodView = view;
                closest = distance;
            }
        }

        [HarmonyPatch(typeof(BaseAI), "IdleMovement")]
        private static class FeedWhileIdle
        {
            private static bool Prefix(BaseAI __instance, float __0)
            {
                // AnimalAI reaches idle movement on the network owner after checking fire and threats.
                return !(__instance is AnimalAI ai && ai.TryGetComponent(out HareFeeding feeding) &&
                    feeding.TryFeed(ai, __0));
            }
        }
    }
}
