using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Composition;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Design.Contracts;
using UnityEngine;

namespace InkStone.Bootstrap
{

public sealed class DesignDemoInstaller : MonoBehaviour, IGameInstaller
{
    private const string DesignScenePath = "Assets/SceneModules/Design/Scenes/Design.unity";

    public void Install(IGameCompositionBuilder builder)
    {
        builder.RegisterScene(new SceneRegistration(DesignSceneId.Value, DesignScenePath));
        builder.SetEntryPoint(new DesignDemoEntryPoint(builder.Navigator));
    }

    private sealed class DesignDemoEntryPoint : IGameEntryPoint
    {
        private readonly ISceneNavigator _navigator;

        public DesignDemoEntryPoint(ISceneNavigator navigator)
        {
            _navigator = navigator;
        }

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            var stone = new DesignStoneSnapshot(
                DesignStoneShape.Rectangular,
                DesignStoneMaterial.DuanStone,
                DesignStoneGrade.Common);
            var result = await _navigator.NavigateAsync<DesignRequest, DesignResult>(
                DesignSceneId.Value,
                new DesignRequest(stone),
                cancellationToken);

            Debug.Log(Describe(result));
        }

        private static string Describe(DesignResult result)
        {
            if (result.Outcome == DesignOutcome.Cancelled || result.Route == null)
            {
                return "Design completed with outcome 'Cancelled'.";
            }

            var processes = string.Join(", ", result.Route.SubsequentProcesses.Select(process => process.ToString()));
            return $"Design selected route '{result.Route.DisplayName}' ({result.Route.Id}). " +
                   $"Subsequent processes: {processes}.";
        }
    }
}
}