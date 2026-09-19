using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Composition;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Quarry.Contracts;
using UnityEngine;

namespace InkStone.Bootstrap
{

public sealed class QuarryDemoInstaller : MonoBehaviour, IGameInstaller
{
    private const string QuarryScenePath = "Assets/SceneModules/Quarry/Scenes/Quarry.unity";

    [SerializeField, Min(0)]
    private int _startingStamina = 3;

    public void Install(IGameCompositionBuilder builder)
    {
        builder.RegisterScene(new SceneRegistration(QuarrySceneId.Value, QuarryScenePath));
        builder.SetEntryPoint(new QuarryDemoEntryPoint(builder.Navigator, _startingStamina));
    }

    private sealed class QuarryDemoEntryPoint : IGameEntryPoint
    {
        private readonly ISceneNavigator _navigator;
        private readonly int _startingStamina;

        public QuarryDemoEntryPoint(ISceneNavigator navigator, int startingStamina)
        {
            _navigator = navigator;
            _startingStamina = startingStamina;
        }

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            var result = await _navigator.NavigateAsync<QuarryRequest, QuarryResult>(
                QuarrySceneId.Value,
                new QuarryRequest(_startingStamina),
                cancellationToken);

            Debug.Log(Describe(result));
        }

        private static string Describe(QuarryResult result)
        {
            if (result.Outcome != QuarryOutcome.Succeeded || result.Stone == null)
            {
                return $"Quarry completed with outcome '{result.Outcome}'.";
            }

            return $"Quarry produced {result.Stone.Grade} {result.Stone.Material} " +
                   $"in {result.Stone.Shape} shape and consumed {result.ConsumedStamina} stamina.";
        }
    }
}
}
