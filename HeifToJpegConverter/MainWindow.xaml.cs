using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using ImageMagick;
using Microsoft.Win32;

namespace HeifToJpegConverter
{
    public partial class MainWindow : Window
    {
        private List<string> selectedFiles = new List<string>();
        private List<string> errorMessages = new List<string>();

        public MainWindow()
        {
            InitializeComponent();
        }

        private void SelectFilesButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "HEIF Files (*.heic;*.heif)|*.heic;*.heif|All Files (*.*)|*.*";
            openFileDialog.Multiselect = true;
            openFileDialog.Title = "HEIF ファイルを選択してください";

            if (openFileDialog.ShowDialog() == true)
            {
                selectedFiles.Clear();
                selectedFiles.AddRange(openFileDialog.FileNames);
                UpdateFileList();
            }
        }

        private void UpdateFileList()
        {
            FileListBox.Items.Clear();

            foreach (var file in selectedFiles)
            {
                var fileName = Path.GetFileName(file);
                var fileSize = new FileInfo(file).Length / (1024 * 1024);
                FileListBox.Items.Add($"{fileName} ({fileSize} MB)");
            }

            FileCountLabel.Text = $"ファイル数: {selectedFiles.Count}";
            ConvertButton.IsEnabled = selectedFiles.Count > 0;
            MessageLabel.Text = "";
            errorMessages.Clear();
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            selectedFiles.Clear();
            UpdateFileList();
            ProgressBar.Value = 0;
            ProgressTextLabel.Text = "0 / 0";
            StatusLabel.Text = "状態: 待機中";
        }

        private void ConvertButton_Click(object sender, RoutedEventArgs e)
        {
            if (selectedFiles.Count == 0)
            {
                MessageBox.Show("変換するファイルを選択してください。", "エラー", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ConvertButton.IsEnabled = false;
            errorMessages.Clear();
            MessageLabel.Text = "";

            try
            {
                ConvertHeifToJpeg();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"予期しないエラーが発生しました：\n{ex.Message}", 
                    "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                ConvertButton.IsEnabled = true;
                ShowConversionResult();
            }
        }

        private void ConvertHeifToJpeg()
        {
            int totalFiles = selectedFiles.Count;
            int convertedCount = 0;

            ProgressBar.Maximum = totalFiles;
            ProgressBar.Value = 0;
            StatusLabel.Text = "状態: 変換中...";

            for (int i = 0; i < totalFiles; i++)
            {
                string inputFile = selectedFiles[i];

                try
                {
                    ProgressTextLabel.Text = $"{i + 1} / {totalFiles}";
                    this.Dispatcher.Invoke(() => { });

                    if (!File.Exists(inputFile))
                    {
                        errorMessages.Add($"ファイルが見つかりません: {Path.GetFileName(inputFile)}");
                        ProgressBar.Value++;
                        continue;
                    }

                    string? directory = Path.GetDirectoryName(inputFile);
                    if (string.IsNullOrEmpty(directory))
                    {
                        errorMessages.Add($"ディレクトリ取得失敗: {Path.GetFileName(inputFile)}");
                        ProgressBar.Value++;
                        continue;
                    }

                    string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(inputFile);
                    string outputFile = Path.Combine(directory, fileNameWithoutExtension + ".jpg");

                    using (MagickImage image = new MagickImage(inputFile))
                    {
                        image.Format = MagickFormat.Jpeg;
                        image.Quality = 90;
                        image.Write(outputFile);
                    }

                    convertedCount++;
                    ProgressBar.Value++;
                }
                catch (Exception ex)
                {
                    errorMessages.Add($"{Path.GetFileName(inputFile)}: {ex.Message}");
                    ProgressBar.Value++;
                }

                this.Dispatcher.Invoke(() => { });
            }

            StatusLabel.Text = "状態: 変換完了";
        }

        private void ShowConversionResult()
        {
            int successCount = selectedFiles.Count - errorMessages.Count;
            string resultMessage = $"変換完了：{successCount} / {selectedFiles.Count} ファイル\n\n";

            if (errorMessages.Count > 0)
            {
                resultMessage += "エラーが発生したファイル:\n";
                resultMessage += string.Join("\n", errorMessages.Take(10));

                if (errorMessages.Count > 10)
                {
                    resultMessage += $"\n... 他 {errorMessages.Count - 10} 件";
                }

                MessageBox.Show(resultMessage, "変換結果", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
                MessageLabel.Text = $"⚠ {errorMessages.Count} 件のエラーが発生しました";
            }
            else
            {
                MessageBox.Show($"すべてのファイルが正常に変換されました。\n\n{successCount} ファイルを JPEG に変換しました。", 
                    "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                MessageLabel.Text = "✓ すべてのファイルが正常に変換されました";
            }
        }
    }
}