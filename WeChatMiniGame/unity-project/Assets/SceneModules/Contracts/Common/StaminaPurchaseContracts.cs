using System;
using System.Threading;
using System.Threading.Tasks;

namespace InkStone.SceneModules.Contracts.Common
{
    /// <summary>Single source of truth for the small stamina refill sold by scene UI.</summary>
    public static class StaminaPurchaseDefinition
    {
        public const int CoinCost = InkStone.Global.Contracts.Content.StaminaPurchaseRules.CoinCost;
        public const int StaminaGain = InkStone.Global.Contracts.Content.StaminaPurchaseRules.StaminaGain;
    }

    /// <summary>
    /// Narrow scene capability for a stamina purchase. Scene modules receive snapshots and this
    /// capability only; they never access currency, stamina, or persistence systems directly.
    /// </summary>
    public interface IStaminaPurchaseSubmission
    {
        Task<StaminaPurchaseReceipt> PurchaseAsync(CancellationToken cancellationToken);
    }

    public sealed class StaminaPurchaseReceipt
    {
        public StaminaPurchaseReceipt(
            bool succeeded,
            int currentStamina,
            int maximumStamina,
            int coins,
            string message = null)
        {
            if (maximumStamina <= 0) throw new ArgumentOutOfRangeException(nameof(maximumStamina));
            if (currentStamina < 0 || currentStamina > maximumStamina)
                throw new ArgumentOutOfRangeException(nameof(currentStamina));
            if (coins < 0) throw new ArgumentOutOfRangeException(nameof(coins));

            Succeeded = succeeded;
            CurrentStamina = currentStamina;
            MaximumStamina = maximumStamina;
            Coins = coins;
            Message = string.IsNullOrWhiteSpace(message) ? null : message.Trim();
        }

        public bool Succeeded { get; }
        public int CurrentStamina { get; }
        public int MaximumStamina { get; }
        public int Coins { get; }
        public string Message { get; }
    }

    public sealed class UnavailableStaminaPurchaseSubmission : IStaminaPurchaseSubmission
    {
        public static readonly UnavailableStaminaPurchaseSubmission Instance = new UnavailableStaminaPurchaseSubmission();

        public Task<StaminaPurchaseReceipt> PurchaseAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new StaminaPurchaseReceipt(false, 0, 1, 0, "体力购买服务尚未配置。"));
    }
}
