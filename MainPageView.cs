using CommunityToolkit.Maui.Markup;
using CommunityToolkit.Maui.Views;
using static CommunityToolkit.Maui.Markup.GridRowsColumns;
using Microsoft.Maui.Media;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Text.Json;





#if ANDROID
using vp2.Platforms.Android;
#endif

namespace vp2
{
    public class MainPageView : ContentPage
    {
        Label _titleLabel;
        Picker _saveNumberPicker;
        Entry _inputEntry;
        Slider _pitchSlider;
        Slider _speedRateSlider;
        MediaElement _mediaElement;
        VerticalStackLayout _overlay;

        private readonly string _fileNameTxtPrefix = "text";
        private readonly string _fileNameWavPrefix = "speech";
        private readonly int MaxSaveData = 99;

        public MainPageView()
        {
            Content = new Grid
            {
                Children =
                {
                    new ScrollView
                    {
                        Content = new VerticalStackLayout
                        {
                            Spacing = 20,
                            Padding = 30,
                            Children =
                            {
                                new Label().Text("VOICE PLAYER")
                                           .FontSize(32)
                                           .Assign(out _titleLabel),

                                new Frame
                                {
                                    BorderColor = Colors.LightGray,
                                    CornerRadius = 8,
                                    HasShadow = true,
                                    Content = new VerticalStackLayout
                                    {
                                        new Label().Text($"設定番号（最大{MaxSaveData}個まで保存可能）："),
                                        new Picker().TextColor(Colors.Black)
                                                    .Assign(out _saveNumberPicker)
                                                    .Invoke(p => p.SelectedIndexChanged += (s,e) =>
                                                    {
                                                        LoadSavedData();
                                                    }),
                                    },
                                },

                                new Frame
                                {
                                    BorderColor = Colors.LightGray,
                                    CornerRadius = 8,
                                    HasShadow = true,
                                    Content = new VerticalStackLayout
                                    {
                                        new Label().Text("読み上げテキスト："),
                                        new Entry().Placeholder("テキストを入力")
                                                   .TextStart()
                                                   .Assign(out _inputEntry),
                                    },
                                },

                                new Frame
                                {
                                    BorderColor = Colors.LightGray,
                                    CornerRadius = 8,
                                    HasShadow = true,
                                    Content = new VerticalStackLayout
                                    {
                                        new Label().Text("ピッチ："),
                                        new Label().Text("0.5:低音, 1.0:通常, 2.0:高音"),
                                        new Slider(0.5, 2.0, 1.0).Assign(out _pitchSlider),
                                        new Label().Bind(Label.TextProperty, source: _pitchSlider, path: nameof(Slider.Value), stringFormat: "{0:F1}")
                                                    .Width(40),
                                    },
                                },

                                new Frame
                                {
                                    BorderColor = Colors.LightGray,
                                    CornerRadius = 8,
                                    HasShadow = true,
                                    Content = new VerticalStackLayout
                                    {
                                        new Label().Text("読み上げ速度："),
                                        new Label().Text("0.5:遅い, 1.0:通常, 2.0:速い"),
                                        new Slider(0.5, 2.0, 1.0).Assign(out _speedRateSlider),
                                        new Label().Bind(Label.TextProperty, source: _speedRateSlider, path: nameof(Slider.Value), stringFormat: "{0:F1}")
                                                   .Width(40),
                                    },
                                },


                                new Button().Text("テキストを音声に保存")
                                            .BackgroundColor(Colors.Blue)
                                            .TextColor(Colors.White)
                                            .Invoke(btn => btn.Clicked += (s, e) => SaveInputTextAsync()),

                                new Button().Text("保存した音声を再生")
                                            .BackgroundColor(Colors.Blue)
                                            .TextColor(Colors.White)
                                            .Invoke(btn => btn.Clicked += (s, e) =>
                                            {
                                                PlayWavFile();
                                            }),

                                //new Button().Text("キャッシュクリア（保存した音声データを削除）")
                                //            .BackgroundColor(Colors.Blue)
                                //            .TextColor(Colors.White)
                                //            .Invoke(btn => btn.Clicked += (s,e) =>
                                //            {
                                //                RemoveCaches();
                                //            }),

                                // 再生用にmediaElementを配置（非表示）
                                new MediaElement().Assign(out _mediaElement),

                                /*
                                new Button().Text("debug用")
                                            .BackgroundColor(Colors.Blue)
                                            .TextColor(Colors.White)
                                            .Invoke(btn => btn.Clicked += (s, e) =>
                                            {
                                                //testspeak();
                                                //TextToSpeech.SpeakAsync("test");
        #if ANDROID
                                                var ttsService = new AndroidTtsService();
                                                var lists = ttsService.GetVoicesAsync();
                                                Debug.Write(lists);
        #endif

                                            }),
                                */
                            }
                        }.Center(),
                    },

                    new VerticalStackLayout
                    {
                        BackgroundColor = Color.FromRgba(0, 0, 0, 0.4), // 半透明の黒
                        IsVisible = false, // 最初は隠しておく
                        InputTransparent = false, // 下のボタンを押させない
                        Children =
                        {
                            new ActivityIndicator { IsRunning = true, Color = Colors.White }.Center(),
                            new Label { Text = "保存中...", TextColor = Colors.White }.Center(),
                        }
                    }.Center() // 画面中央に配置
                     .Fill()
                     .Assign(out _overlay)
                }
            };

            var listSaveNumber = new List<int>();
            for(int i = 0; i < MaxSaveData; ++i)
            {
                listSaveNumber.Add(i+1);
            }
            _saveNumberPicker.ItemsSource = listSaveNumber;
            _titleLabel.HorizontalTextAlignment = TextAlignment.Center;

            if(_saveNumberPicker.ItemsSource.Count > 0)
            {
                _saveNumberPicker.SelectedIndex = 0;
            }
        }

        private async void SaveInputTextAsync()
        {
            // 処理開始：オーバーレイを表示してロック
            _overlay.IsVisible = true;

            try
            {
                // 設定情報の保存
                var preset = new VoicePreset
                {
                    Text = _inputEntry.Text,
                    Pitch = (float)_pitchSlider.Value,
                    Rate = (float)_speedRateSlider.Value,
                };
                string json = JsonSerializer.Serialize(preset);
                await File.WriteAllTextAsync(GetFileNameJson(), json);

                // 音声ファイルの保存
#if ANDROID
                var ttsService = new AndroidTtsService()
                {
                    Pitch = (float)_pitchSlider.Value,
                    SpeedRate = (float)_speedRateSlider.Value,
                };
                // アプリ専用フォルダ内に保存
                string path = Path.Combine(FileSystem.AppDataDirectory, GetFileNameWav());

                bool success = await ttsService.SaveToAudioFileAsync(preset.Text, path);
#endif

                //await DisplayAlert("成功", $"保存完了:\n{GetFileNameTxt()}", "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("エラー", ex.Message, "OK");
            }
            finally
            {
                // 処理終了：オーバーレイを隠して操作再開
                _overlay.IsVisible = false;
            }
        }

        private async void PlayWavFile()
        {
            string targetPath = Path.Combine(FileSystem.AppDataDirectory, GetFileNameWav());
            if (File.Exists(targetPath))
            {
                _mediaElement.Source = MediaSource.FromFile(targetPath); // 保存したパスを指定
                _mediaElement.Play();
            }
            else
            {
                await DisplayAlert("エラー", $"ファイルが見つかりません:{targetPath}", "OK");
            }
        }

        private async void testspeak()
        {
            try
            {
                var options = new SpeechOptions {
                    Locale = (await TextToSpeech.Default.GetLocalesAsync()).FirstOrDefault(l => l.Language == "ja")
                };
                await TextToSpeech.Default.SpeakAsync("TextToSpeech再生テスト", options);
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", ex.Message, "OK");
            }
        }

        private string GetFileNameWav()
        {
            return _fileNameWavPrefix + _saveNumberPicker.SelectedIndex + ".wav";
        }

        private string GetFileNameJson()
        {
            return Path.Combine(FileSystem.AppDataDirectory,
                                _fileNameTxtPrefix + _saveNumberPicker.SelectedIndex + ".json");
        }

        private string GetFileNameTxt()
        {
            return Path.Combine(FileSystem.AppDataDirectory,
                                _fileNameTxtPrefix + _saveNumberPicker.SelectedIndex + ".txt");
        }

        private void RemoveCaches()
        {
            // TODO wavとtxtとjsonを全クリア
        }

        private void LoadSavedData()
        {
            string targetFilePath = GetFileNameJson();
            if (File.Exists(targetFilePath))
            {
                string jsonString = File.ReadAllText(targetFilePath, System.Text.Encoding.UTF8);
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                VoicePreset? preset = JsonSerializer.Deserialize<VoicePreset>(jsonString, options);
                
                _inputEntry.Text = preset?.Text ?? string.Empty;
                _pitchSlider.Value = preset?.Pitch ?? 1.0;
                _speedRateSlider.Value = preset?.Rate ?? 1.0;
            }
            else
            {
                _inputEntry.Text = string.Empty;
                _pitchSlider.Value = 1.0;
                _speedRateSlider.Value = 1.0;
            }
        }
    }
}