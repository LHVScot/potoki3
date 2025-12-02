using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace ThreadTasks
{
    public partial class MainWindow : Window
    {
        private Thread? numThread = null;
        private Thread? letterThread = null;
        private Thread? charThread = null;
        private bool running = false;

        private List<Thread> copyThreads = new List<Thread>();
        private bool copyRunning = false;
        private bool copyPaused = false;
        private ManualResetEvent copyPauseEvent = new ManualResetEvent(true);

        public MainWindow()
        {
            InitializeComponent();
        }

        // Задание 1
        private void StartNumBtn_Click(object sender, RoutedEventArgs e)
        {
            if (numThread != null && numThread.IsAlive)
                return;

            running = true;
            ThreadPriority priority = GetPriority(numPriorityCombo.SelectedIndex);
            numThread = new Thread(() => GenerateNumbers(priority));
            numThread.Priority = priority;
            numThread.Start();
        }

        private void GenerateNumbers(ThreadPriority priority)
        {
            Random rand = new Random();
            while (running)
            {
                Dispatcher.Invoke(() =>
                {
                    outputBox.AppendText(rand.Next(100).ToString() + " ");
                });
                Thread.Sleep(500);
            }
        }

        private void StartLetterBtn_Click(object sender, RoutedEventArgs e)
        {
            if (letterThread != null && letterThread.IsAlive)
                return;

            running = true;
            ThreadPriority priority = GetPriority(letterPriorityCombo.SelectedIndex);
            letterThread = new Thread(() => GenerateLetters(priority));
            letterThread.Priority = priority;
            letterThread.Start();
        }

        private void GenerateLetters(ThreadPriority priority)
        {
            string letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            Random rand = new Random();
            while (running)
            {
                Dispatcher.Invoke(() =>
                {
                    outputBox.AppendText(letters[rand.Next(letters.Length)] + " ");
                });
                Thread.Sleep(500);
            }
        }

        private void StartCharBtn_Click(object sender, RoutedEventArgs e)
        {
            if (charThread != null && charThread.IsAlive)
                return;

            running = true;
            ThreadPriority priority = GetPriority(charPriorityCombo.SelectedIndex);
            charThread = new Thread(() => GenerateChars(priority));
            charThread.Priority = priority;
            charThread.Start();
        }

        private void GenerateChars(ThreadPriority priority)
        {
            string chars = "!@#$%^&*()_+-=[]{}|;:,.<>?";
            Random rand = new Random();
            while (running)
            {
                Dispatcher.Invoke(() =>
                {
                    outputBox.AppendText(chars[rand.Next(chars.Length)] + " ");
                });
                Thread.Sleep(500);
            }
        }

        private ThreadPriority GetPriority(int index)
        {
            switch (index)
            {
                case 0: return ThreadPriority.Lowest;
                case 1: return ThreadPriority.BelowNormal;
                case 2: return ThreadPriority.Normal;
                case 3: return ThreadPriority.AboveNormal;
                case 4: return ThreadPriority.Highest;
                default: return ThreadPriority.Normal;
            }
        }

        private void StopAllBtn_Click(object sender, RoutedEventArgs e)
        {
            running = false;
            outputBox.Clear();
        }

        // Задания 2-3
        private void BrowseSourceBtn_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg = new OpenFileDialog();
            if (dlg.ShowDialog() == true)
                sourceFileBox.Text = dlg.FileName;
        }

        private void BrowseDestBtn_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog dlg = new SaveFileDialog();
            if (dlg.ShowDialog() == true)
                destFileBox.Text = dlg.FileName;
        }

        private void StartCopyBtn_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(sourceFileBox.Text) || !File.Exists(sourceFileBox.Text))
            {
                MessageBox.Show("Укажите существующий исходный файл");
                return;
            }

            if (string.IsNullOrEmpty(destFileBox.Text))
            {
                MessageBox.Show("Укажите путь для копирования");
                return;
            }

            if (!int.TryParse(threadCountBox.Text, out int threadCount) || threadCount < 1)
            {
                threadCount = 1;
            }

            copyRunning = true;
            copyPaused = false;
            copyPauseEvent.Set();
            copyLog.Clear();

            long fileSize = new FileInfo(sourceFileBox.Text).Length;
            long chunkSize = fileSize / threadCount;

            copyProgress.Maximum = fileSize;
            copyProgress.Value = 0;

            for (int i = 0; i < threadCount; i++)
            {
                long start = i * chunkSize;
                long end = (i == threadCount - 1) ? fileSize : start + chunkSize - 1;

                Thread t = new Thread(() => CopyChunk(start, end, i));
                copyThreads.Add(t);
                t.Start();
            }
        }

        private void CopyChunk(long start, long end, int threadId)
        {
            try
            {
                using (FileStream source = new FileStream(sourceFileBox.Text, FileMode.Open, FileAccess.Read))
                using (FileStream dest = new FileStream(destFileBox.Text, FileMode.OpenOrCreate, FileAccess.Write))
                {
                    source.Position = start;
                    dest.Position = start;

                    byte[] buffer = new byte[8192];
                    long totalCopied = 0;
                    long toCopy = end - start + 1;

                    while (totalCopied < toCopy && copyRunning)
                    {
                        copyPauseEvent.WaitOne();

                        if (!copyRunning) break;

                        int bytesToRead = (int)Math.Min(buffer.Length, toCopy - totalCopied);
                        int bytesRead = source.Read(buffer, 0, bytesToRead);

                        if (bytesRead == 0) break;

                        dest.Write(buffer, 0, bytesRead);
                        totalCopied += bytesRead;

                        Dispatcher.Invoke(() =>
                        {
                            copyProgress.Value += bytesRead;
                            copyLog.AppendText($"Поток {threadId}: скопировано {totalCopied} из {toCopy}\n");
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() => copyLog.AppendText($"Ошибка в потоке {threadId}: {ex.Message}\n"));
            }
        }

        private void PauseCopyBtn_Click(object sender, RoutedEventArgs e)
        {
            if (copyPaused)
            {
                copyPauseEvent.Set();
                copyPaused = false;
                copyStatus.Text = "Копирование продолжено";
            }
            else
            {
                copyPauseEvent.Reset();
                copyPaused = true;
                copyStatus.Text = "Копирование на паузе";
            }
        }

        private void StopCopyBtn_Click(object sender, RoutedEventArgs e)
        {
            copyRunning = false;
            copyPauseEvent.Set();

            foreach (var thread in copyThreads)
            {
                if (thread.IsAlive)
                    thread.Join(1000);
            }

            copyThreads.Clear();
            copyStatus.Text = "Копирование остановлено";
        }

        // Задание 6
        private async void CalcFactBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(factorialBox.Text, out int n) || n < 0)
            {
                MessageBox.Show("Введите неотрицательное целое число");
                return;
            }

            factProgress.Visibility = Visibility.Visible;
            factProgress.IsIndeterminate = true;
            factorialResult.Clear();

            try
            {
                string result = await Task.Run(() => CalculateFactorial(n));
                factorialResult.Text = result;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
            finally
            {
                factProgress.Visibility = Visibility.Hidden;
            }
        }

        private string CalculateFactorial(int n)
        {
            System.Numerics.BigInteger result = 1;
            for (int i = 2; i <= n; i++)
            {
                result *= i;
            }
            return result.ToString();
        }

        // Задание 7
        private async void CalcPowerBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!double.TryParse(powerBaseBox.Text, out double baseNum))
            {
                MessageBox.Show("Введите корректное число");
                return;
            }

            if (!int.TryParse(powerExpBox.Text, out int exponent))
            {
                MessageBox.Show("Введите корректную степень");
                return;
            }

            powerProgress.Visibility = Visibility.Visible;
            powerProgress.IsIndeterminate = true;
            powerResult.Clear();

            try
            {
                double result = await Task.Run(() => CalculatePower(baseNum, exponent));
                powerResult.Text = result.ToString();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
            finally
            {
                powerProgress.Visibility = Visibility.Hidden;
            }
        }

        private double CalculatePower(double baseNum, int exponent)
        {
            double result = 1;
            for (int i = 0; i < Math.Abs(exponent); i++)
            {
                result *= baseNum;
            }
            return exponent >= 0 ? result : 1 / result;
        }

        // Задание 8
        private async void AnalyzeTextBtn_Click(object sender, RoutedEventArgs e)
        {
            string text = textInput.Text;
            if (string.IsNullOrEmpty(text))
            {
                MessageBox.Show("Введите текст для анализа");
                return;
            }

            vowelsCount.Clear();
            consonantsCount.Clear();
            totalCharsCount.Clear();

            await Task.Run(() =>
            {
                int vowels = 0;
                int consonants = 0;
                int total = 0;

                string vowelsStr = "аеёиоуыэюяАЕЁИОУЫЭЮЯaeiouAEIOU";
                string consonantsStr = "бвгджзйклмнпрстфхцчшщБВГДЖЗЙКЛМНПРСТФХЦЧШЩbcdfghjklmnpqrstvwxyzBCDFGHJKLMNPQRSTVWXYZ";

                foreach (char c in text)
                {
                    if (vowelsStr.Contains(c))
                        vowels++;
                    else if (consonantsStr.Contains(c))
                        consonants++;

                    if (!char.IsWhiteSpace(c))
                        total++;
                }

                Dispatcher.Invoke(() =>
                {
                    vowelsCount.Text = vowels.ToString();
                    consonantsCount.Text = consonants.ToString();
                    totalCharsCount.Text = total.ToString();
                });
            });
        }
    }
}