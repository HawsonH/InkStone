using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using InkStone.GameContent.Art;
using InkStone.Global.Contracts.Navigation;
using InkStone.Global.Contracts.Feedback;
using InkStone.SceneModules.Carving.Contracts;
using InkStone.Shared;
using UnityEngine;

using InkStone.SceneModules.CraftPresentation;
namespace InkStone.SceneModules.Carving
{
    public sealed class CarvingSceneRoot : MonoBehaviour, ISceneModule<CarvingRequest, CarvingResult>
    {
        [SerializeField] CarvingPathLibrary pathLibrary;
        [SerializeField] ArtSpriteCatalog artCatalog;
        [SerializeField] CarvingTraceGameplay lineTrace;
        [SerializeField] HandmakeWorkbench workbench;
        [SerializeField] WorkbenchToolPointer toolPointer;
        [SerializeField] string nextSceneName = "Polishing";

        readonly SceneModuleSession<CarvingRequest, CarvingResult> _session =
            new(CarvingSceneId.Value, CarvingResult.Cancelled);
        public SceneId Id => CarvingSceneId.Value;
        public Task<CarvingResult> Completion => _session.Completion;
        ISceneFeedback _feedback = NullSceneFeedback.Instance;
        public void Initialize(SceneModuleContext context)
        {
            _session.Initialize(context);
            _feedback = context.Feedback;
        }
        public void Initialize(SceneModuleContext context, CarvingRequest request) => _session.Initialize(context, request);
        public void Dispose() => _session.Dispose();

        int _stepIndex;
        float _scoreSum;
        int _scoreCount;
        IReadOnlyList<Sprite> _frames = Array.Empty<Sprite>();
        bool _assetReady;
        Sprite _draft;

        void ISceneModule.Start()
        {
            _session.Start();
            CraftSceneUi.CreateBackButton(transform, () => _session.Complete(CarvingResult.Cancelled()));
            AutoBind();
            ConfigureSceneCamera();
            if (!TryResolveSequence(out var error))
            {
                lineTrace.ClearPath();
                workbench.ClearStone();
                Debug.LogError("CarvingSceneRoot: " + error, this);
                workbench.SetProgress(0f, error);
                return;
            }
            workbench.ConfigureStage(HandmakeWorkbenchStage.Carving);
            workbench.SetStoneViewportWidthRatio(.8f);
            workbench.SetStoneSprite(_draft);
            lineTrace.SetChipSource(_draft);
            toolPointer.Configure(HandmakeWorkbenchStage.Carving);
            toolPointer.SetOperationAllowed(() => _assetReady && lineTrace.IsTracing);
            lineTrace.ProgressChanged += OnTraceProgress;
            lineTrace.SegmentCompleted += OnStepCompleted;
            lineTrace.EffectiveContact += OnEffectiveContact;
            lineTrace.ContactStopped += StopContactFeedback;
            lineTrace.StrokeCompleted += OnStrokeCompleted;
            _assetReady = true;
            BeginStep(0);
        }

        private void ConfigureSceneCamera()
        {
            // The carving background, stone, and guide strokes are authored as world-space sprites.
            // SceneModuleViewport defaults to a UI-only mask, so restore this module's visible layer
            // before the workbench renders its first frame.
            var sceneCamera = SceneModuleViewport.EnsureCamera(gameObject.scene);
            var fixedPortraitViewport = sceneCamera.GetComponent<PortraitFixedDisplay>();
            if (fixedPortraitViewport != null)
                fixedPortraitViewport.enabled = false;

            // The workbench background is a cover sprite, so Carving must render to the real
            // device viewport. A legacy fixed-aspect component left black pillar/letter boxes.
            sceneCamera.rect = new Rect(0f, 0f, 1f, 1f);
            sceneCamera.cullingMask |= 1 << gameObject.layer;
        }

        void OnDestroy()
        {
            Dispose();
            if (lineTrace == null)
                return;
            lineTrace.ProgressChanged -= OnTraceProgress;
            lineTrace.SegmentCompleted -= OnStepCompleted;
            lineTrace.EffectiveContact -= OnEffectiveContact;
            lineTrace.ContactStopped -= StopContactFeedback;
            lineTrace.StrokeCompleted -= OnStrokeCompleted;
        }

        void AutoBind()
        {
            if (lineTrace == null)
                lineTrace = GetComponent<CarvingTraceGameplay>() ?? CraftSceneUi.FindInScene<CarvingTraceGameplay>(this);
            if (workbench == null)
                workbench = CraftSceneUi.FindInScene<HandmakeWorkbench>(this);
            if (workbench == null)
            {
                workbench = new GameObject("HandmakeWorkbench").AddComponent<HandmakeWorkbench>();
                workbench.transform.SetParent(transform, false);
            }
            if (toolPointer == null)
                toolPointer = CraftSceneUi.FindInScene<WorkbenchToolPointer>(this);
            if (toolPointer == null)
                toolPointer = workbench.gameObject.AddComponent<WorkbenchToolPointer>();
            if (pathLibrary == null)
                pathLibrary = CarvingPathLibrary.Load();
        }

        void BeginStep(int index)
        {
            _stepIndex = index;
            if (index >= StepCount())
            {
                FinishCarve();
                return;
            }

            string error = null;
            if (!_assetReady || pathLibrary == null ||
                !pathLibrary.TryGetExact(
                    _session.Request.SourceStone.RawStoneContentId,
                    _session.Request.DesignId,
                    index,
                    out var path,
                    out error))
            {
                lineTrace.ClearPath();
                Debug.LogError("CarvingSceneRoot: " + error, this);
                workbench.SetProgress(0f, "缺少走线文件");
                return;
            }
            workbench.ShowStageSprite(index == 0 ? _draft : _frames[index - 1], true);
            workbench.SetProgress(StepCount() == 0 ? 0f : index / (float)StepCount());
            lineTrace.SetChipSource(index == 0 ? _draft : _frames[index - 1]);
            lineTrace.SetStep(path, workbench.StoneSurface);
        }

        void OnTraceProgress(float coverage, float accuracy)
        {
            var total = StepCount();
            var processProgress = total <= 0 ? 0f : Mathf.Clamp01((_stepIndex + coverage) / total);
            workbench.SetProgress(processProgress, "准度 {0}", Mathf.RoundToInt(accuracy));
        }

        void OnEffectiveContact() => _feedback.ReportContact(FeedbackCue.CarvingContact);
        void StopContactFeedback() => _feedback.StopContact();
        void OnStrokeCompleted(int _) { _feedback.StopContact(); _feedback.Play(FeedbackCue.StrokeComplete); }
        void OnDisable() => _feedback.StopContact();

        void OnStepCompleted(float score)
        {
            _scoreSum += score;
            _scoreCount++;
            // BeginStep owns the displayed source: Draft, 001, 002, ... .
            BeginStep(_stepIndex + 1);
        }

        void ShowFrame(float progress)
        {
            if (_frames.Count == 0) return;
            var sequence = Mathf.Clamp(Mathf.CeilToInt(progress * _frames.Count), 1, _frames.Count);
            workbench.ShowStageSprite(_frames[sequence - 1]);
        }

        void FinishCarve()
        {
            _feedback.StopContact();
            _feedback.Play(FeedbackCue.StageComplete);
            lineTrace.ClearPath();
            ShowFrame(1f);
            var average = _scoreCount == 0 ? 0f : _scoreSum / _scoreCount;
            workbench.SetProgress(1f);
            workbench.ShowAction("继续", () =>
                _session.Complete(CarvingResult.Succeeded(CraftContent.Score(average))));
        }

        int StepCount()
        {
            return _frames.Count;
        }

        bool TryResolveSequence(out string error)
        {
            var request = _session.Request;
            if (request == null || artCatalog == null || pathLibrary == null)
            {
                error = "雕刻内容目录或走线目录未绑定。";
                return false;
            }

            if (!artCatalog.TryGetExact(ArtAssetKey.Draft(request.SourceStone.RawStoneContentId,
                    request.DesignId, DraftSpriteRole.Main), out _draft) || _draft == null)
            {
                error = "Missing Draft/Main: " + request.SourceStone.RawStoneContentId + " / " + request.DesignId;
                return false;
            }
            return AuthoredProcessArt.TryValidateCarving(
                artCatalog,
                pathLibrary,
                request.SourceStone.RawStoneContentId,
                request.DesignId,
                out _frames,
                out error);
        }

    }
}
