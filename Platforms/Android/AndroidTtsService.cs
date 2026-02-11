using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Android.Content;
using Android.Speech.Tts;


// 名前を明示的に指定して衝突を避ける
using AndroidTts = Android.Speech.Tts.TextToSpeech;
using OperationResult = Android.Speech.Tts.OperationResult;
using UtteranceProgressListener = Android.Speech.Tts.UtteranceProgressListener;

namespace vp2.Platforms.Android
{
    public class AndroidTtsService
    {
        private AndroidTts _tts; // 別名を使用
        private bool _isInitialized;
        private TaskCompletionSource<bool> _saveTaskSource;

        public float Pitch { init; private get; } = 1.0f;
        public float SpeedRate { init; private get; } = 1.0f;

        public AndroidTtsService()
        {
            _tts = new AndroidTts(Platform.AppContext, new TtsListener(() => _isInitialized = true));
        }

        public async Task<bool> SaveToAudioFileAsync(string text, string filePath)
        {
            // 1. 保存完了を待つための「合図」を準備
            _saveTaskSource = new TaskCompletionSource<bool>();

            while (!_isInitialized) await Task.Delay(100);

            var file = new Java.IO.File(filePath);

            _tts.SetPitch(Pitch);
            _tts.SetSpeechRate(SpeedRate);
            var locale = new Java.Util.Locale("ja", "JP");
            _tts.SetLanguage(locale);

            var allVoices = _tts.Voices;
            var targetVoice = allVoices.FirstOrDefault(v => v.Name == "ja-jp-x-jab-local");
            if (targetVoice != null)
            {
                _tts.SetVoice(targetVoice);
            }

            //var checklist = allVoices.Where(v => v.Locale?.Language == "ja").Select(v => v.Name).ToList() ?? new List<string>();
            // 以下、開発環境で確認できたjpの一覧
            // "ja-JP-language"
            // "ja-jp-x-jab-network"
            // "ja-jp-x-htm-network"
            // "ja-jp-x-jad-network"
            // "ja-jp-x-jab-local"
            // "ja-jp-x-jad-local"
            // "ja-jp-x-jac-local"
            // "ja-jp-x-jac-network"
            // "ja-jp-x-htm-local"

            // リスナーをセット
            _tts.SetOnUtteranceProgressListener(new TtsSaveListener(_saveTaskSource));

            string utteranceId = "unique_id_" + DateTime.Now.Ticks;
            var result = _tts.SynthesizeToFile(text, null, file, utteranceId);

            if (result == OperationResult.Error) return false;

            // 3. 合図（OnDone）が来るまでここで待機する
            return await _saveTaskSource.Task;
        }

        public async Task<List<string>> GetVoicesAsync()
        {
            // 1. 初期化が終わるまで待機 (前回作った _isInitialized フラグを活用)
            int retryCount = 0;
            while (!_isInitialized && retryCount < 50)
            {
                await Task.Delay(100);
                retryCount++;
            }
            // 日本語のVoiceだけを抽出
            return _tts.Voices?.Where(v => v.Locale?.Language == "ja").Select(v => v.Name).ToList() ?? new List<string>();
        }

        private class TtsListener : Java.Lang.Object, AndroidTts.IOnInitListener
        {
            private readonly Action _onSuccess;
            public TtsListener(Action onSuccess) => _onSuccess = onSuccess;
            public void OnInit(OperationResult status)
            {
                if (status == OperationResult.Success) _onSuccess();
            }
        }

        // 保存状態を監視する内部クラス
        private class TtsSaveListener : UtteranceProgressListener
        {
            private readonly TaskCompletionSource<bool> _tcs;
            public TtsSaveListener(TaskCompletionSource<bool> tcs) => _tcs = tcs;

            public override void OnStart(string utteranceId) { }

            public override void OnDone(string utteranceId)
            {
                // 保存完了の合図を送る
                _tcs.TrySetResult(true);
            }

            public override void OnError(string utteranceId)
            {
                _tcs.TrySetResult(false);
            }
        }
    }
}
