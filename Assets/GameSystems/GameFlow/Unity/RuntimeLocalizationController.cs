using InkStone.Global.Contracts.Localization;
using InkStone.Shared;
using UnityEngine;

namespace InkStone.GameSystems.GameFlow.Unity
{
/// <summary>Applies saved language before scene modules are opened.</summary>
public sealed class RuntimeLocalizationController : MonoBehaviour
{
    public void Initialize(GameLanguage language) => LanguageState.Set(language);
}
}
