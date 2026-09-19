using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Composition;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Map.Contracts;
using UnityEngine;

namespace InkStone.Bootstrap
{

public sealed class MapDemoInstaller : MonoBehaviour, IGameInstaller
{
    private const string MapScenePath = "Assets/SceneModules/Map/Scenes/Map.unity";

    public void Install(IGameCompositionBuilder builder)
    {
        builder.RegisterScene(new SceneRegistration(MapSceneId.Value, MapScenePath));
        builder.SetEntryPoint(new MapDemoEntryPoint(builder.Navigator));
    }

    private sealed class MapDemoEntryPoint : IGameEntryPoint
    {
        private readonly ISceneNavigator _navigator;

        public MapDemoEntryPoint(ISceneNavigator navigator)
        {
            _navigator = navigator;
        }

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            var locations = new List<MapLocationSnapshot>
            {
                new("duanxi-quarry", "端溪采石场", "盛产端石，适合制作经典端砚。", MapMaterial.DuanStone, "端石"),
                new("songhua-river", "松花江矿区", "可采集纹理独特的松花石。", MapMaterial.SonghuaStone, "松花石"),
                new("shezhou-mountain", "歙州山场", "可采集质地细腻的歙石。", MapMaterial.SheStone, "歙石")
            };
            var result = await _navigator.NavigateAsync<MapRequest, MapResult>(
                MapSceneId.Value,
                new MapRequest(locations),
                cancellationToken);

            Debug.Log(Describe(result));
        }

        private static string Describe(MapResult result)
        {
            if (result.Outcome == MapOutcome.Cancelled || result.SelectedLocation == null)
            {
                return "Map completed with outcome 'Cancelled'. No location was selected.";
            }

            var location = result.SelectedLocation;
            return $"Map selected location '{location.DisplayName}'. Material: " +
                   $"{location.Material} ({location.MaterialDisplayName}).";
        }
    }
}
}