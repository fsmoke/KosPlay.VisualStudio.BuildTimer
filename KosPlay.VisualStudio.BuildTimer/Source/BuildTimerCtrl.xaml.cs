using System;

using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.PlatformUI;

namespace KosPlay.VisualStudio.BuildTimer
{
    /// <summary>
    /// ViewModel: class to facilitate data-binding with WPF DataGrid.
    /// </summary>
    public class ViewModel
    {
        public ViewModel()
        {
            this.MyDataSource = new ObservableCollection<ProjectBuildInfo>();
            this.ViewSource = new CollectionViewSource();
            this.ViewSource.Source = this.MyDataSource;
        }

        public ObservableCollection<ProjectBuildInfo> MyDataSource { get; set; }

        public CollectionViewSource ViewSource { get; set; }
    }

    /// <summary>
    /// Interaction logic for BuildTimerCtrl.xaml
    /// </summary>
    public partial class BuildTimerCtrl : UserControl, IDisposable
    {
        //
        // Public interface
        //
        public BuildTimerCtrl(BuildTimerWindowPane windowPane)
        {
            m_windowPane = windowPane;
            m_viewModel = new ViewModel();
            this.DataContext = m_viewModel;

            InitializeComponent();
            this.UpdateUI(new List<ProjectBuildInfo>());
            this.OutputString(BuildTimerPackage.GetVersionString());
        }


        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            if (m_disposed || m_themeSubscribed)
                return;

            VSColorTheme.ThemeChanged += OnThemeChanged;
            m_themeSubscribed = true;
            ApplyTheme();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            UnsubscribeFromThemeChanges();
        }

        private void UnsubscribeFromThemeChanges()
        {
            if (!m_themeSubscribed)
                return;

            VSColorTheme.ThemeChanged -= OnThemeChanged;
            m_themeSubscribed = false;
        }

        private void OnThemeChanged(ThemeChangedEventArgs e)
        {
            ApplyThemeAsync().FileAndForget("KosPlay.VisualStudio.BuildTimer/ApplyTheme");
        }

        private async System.Threading.Tasks.Task ApplyThemeAsync()
        {
            // Theme notifications can arrive off the UI thread.
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            if (m_themeSubscribed && !m_disposed)
                ApplyTheme();
        }

        private void ApplyTheme()
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            var background = VSColorTheme.GetThemedColor(EnvironmentColors.ToolWindowBackgroundColorKey);
            var foreground = VSColorTheme.GetThemedColor(EnvironmentColors.ToolWindowTextColorKey);
            var border = VSColorTheme.GetThemedColor(EnvironmentColors.ToolWindowBorderColorKey);
            var selection = VSColorTheme.GetThemedColor(EnvironmentColors.SystemHighlightColorKey);
            var selectionText = VSColorTheme.GetThemedColor(EnvironmentColors.SystemHighlightTextColorKey);
            var alternating = System.Drawing.Color.FromArgb(
                (background.R * 94 + foreground.R * 6) / 100,
                (background.G * 94 + foreground.G * 6) / 100,
                (background.B * 94 + foreground.B * 6) / 100);

            var header = System.Drawing.Color.FromArgb(
                (background.R * 86 + foreground.R * 14) / 100,
                (background.G * 86 + foreground.G * 14) / 100,
                (background.B * 86 + foreground.B * 14) / 100);

            SetThemeBrush("BuildTimer.HeaderBackground", header);
            SetThemeBrush("BuildTimer.Background", background);
            SetThemeBrush("BuildTimer.Foreground", foreground);
            SetThemeBrush("BuildTimer.AlternatingBackground", alternating);
            SetThemeBrush("BuildTimer.Border", border);
            SetThemeBrush("BuildTimer.SelectionBackground", selection);
            SetThemeBrush("BuildTimer.SelectionForeground", selectionText);

            // AvalonDock's generic templates also use WPF system brush keys.
            foreach (var key in new[] { SystemColors.ControlBrushKey, SystemColors.WindowBrushKey,
                SystemColors.ActiveCaptionBrushKey, SystemColors.InactiveCaptionBrushKey,
                SystemColors.GradientActiveCaptionBrushKey, SystemColors.GradientInactiveCaptionBrushKey })
                SetThemeBrush(key, background);
            foreach (var key in new[] { SystemColors.ControlTextBrushKey, SystemColors.WindowTextBrushKey,
                SystemColors.ActiveCaptionTextBrushKey, SystemColors.InactiveCaptionTextBrushKey })
                SetThemeBrush(key, foreground);
            SetThemeBrush(SystemColors.ControlDarkBrushKey, border);
            SetThemeBrush(SystemColors.GrayTextBrushKey, border);
            SetThemeBrush(SystemColors.HighlightBrushKey, selection);
            SetThemeBrush(SystemColors.HighlightTextBrushKey, selectionText);

            WinFormChartCtrl.ApplyTheme(background, foreground, border);
        }

        private void SetThemeBrush(object key, System.Drawing.Color color)
        {
            var brush = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromArgb(color.A, color.R, color.G, color.B));
            brush.Freeze();
            Resources[key] = brush;
        }

        public void Initialize(IBuildInfoExtractionStrategy infoExtractor, SettingsManager settingsManager)
        {

            this.BuildInfoExtractor = infoExtractor;

            this.SettingsManager = settingsManager;

            this.WinFormChartCtrl.ZoomLevel = this.SettingsManager.GetSettings().ZoomLevel;
            this.WinFormChartCtrl.ZoomLevelChanged += this.OnZoomLevelChanged;
            this.UpdateUI();
        }
        private IBuildInfoExtractionStrategy BuildInfoExtractor
        {
            set
            {
                m_buildInfoExtractor = value;
                if (m_buildInfoExtractor != null)
                {
                    m_buildInfoExtractor.BuildInfoUpdated += this.OnBuildInfoUpdated;
                }
            }

            get
            {
                return m_buildInfoExtractor;
            }
        }

        private SettingsManager SettingsManager { get; set; }

        public void OutputString(string message)
        {
            if (OutputWindow != null)
                OutputWindow.AppendText(message);
        }

        private void OnBuildInfoUpdated(object sender, EventArgs args)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            UpdateUI();
        }

        private void OnClearOutputWindow(object sender, RoutedEventArgs args)
        {
            this.OutputWindow.Clear();
        }

        private void OnExportGrid(object sender, RoutedEventArgs args)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            var fileDlg = new System.Windows.Forms.SaveFileDialog();
            fileDlg.Filter = "csv files (*.csv)|*.csv";
            if (fileDlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                try
                {
                    using (System.IO.StreamWriter writer = System.IO.File.CreateText(fileDlg.FileName))
                    {
                        var buildInfo = this.BuildInfoExtractor.GetBuildProgressInfo();
                        BuildInfoUtils.WriteBuildInfoToCSV(buildInfo, writer);
                    }
                }
                catch (Exception e)
                {
                    var package = m_windowPane.Package as BuildTimerPackage;
                    package.LogMessage("Failed to export build information: " + e.Message, LogLevel.Error);
                }
            }
        }

        private void OnZoomLevelChanged(object sender, EventArgs args)
        {
            var settings = this.SettingsManager.GetSettings();
            settings.ZoomLevel = this.WinFormChartCtrl.ZoomLevel;
            this.SettingsManager.SetSettings(settings);
        }

        private void UpdateUI()
        {
            if (BuildInfoExtractor != null)
            {
                var buildInfo = BuildInfoExtractor.GetBuildProgressInfo();
                this.UpdateUI(buildInfo);
            }
        }

        private void UpdateUI(List<ProjectBuildInfo> buildInfo)
        {
            //
            // Hide placeholder or chart depending on the state.
            //
            if (buildInfo == null || buildInfo.Count == 0)
            {
                this.placeHolder.Visibility = Visibility.Visible;
                this.wfHost.Visibility = Visibility.Hidden;
            }
            else
            {
                this.placeHolder.Visibility = Visibility.Hidden;
                this.wfHost.Visibility = Visibility.Visible;
            }

            //
            // Update grid and chart with new data.
            //
            var BuildGraphChart = this.WinFormChartCtrl;
            if (buildInfo == null || buildInfo.Count == 0)
            {
                // update model; grid will update accordingly.
                m_viewModel.MyDataSource.Clear();
                m_viewModel.ViewSource.View.Refresh();
                
                // update chart
                BuildGraphChart.ChartData = new List<KosPlay.VisualStudio.BuildTimer.Controls.ProjectInfo>();
                return;
            }
            else
            {
                m_viewModel.MyDataSource.Clear();
                foreach (var info in buildInfo)
                    m_viewModel.MyDataSource.Add(info);
                m_viewModel.ViewSource.View.Refresh();

                // update chart.
                var sortedInfo = buildInfo.ToList();
                sortedInfo.Sort((i1, i2) =>
                {
                    if (!i1.BuildStartTime.HasValue) return 1;
                    else if (!i2.BuildStartTime.HasValue) return -1;
                    else return (i1.BuildStartTime.Value.CompareTo(i2.BuildStartTime.Value));
                });

                var ctrlProjInfo = new List<KosPlay.VisualStudio.BuildTimer.Controls.ProjectInfo>();
                foreach (var projInfo in sortedInfo)
                {
                    DateTime origin = sortedInfo[0].BuildStartTime.HasValue ?
                        sortedInfo[0].BuildStartTime.Value : new DateTime(2000, 1, 1);
                    double startTimeSecs = 0, endTimeSecs = 0;
                    if (projInfo.BuildDuration.HasValue && projInfo.BuildStartTime.HasValue)
                    {
                        startTimeSecs = (projInfo.BuildStartTime.Value - origin).TotalSeconds;
                        endTimeSecs = startTimeSecs + projInfo.BuildDuration.Value.TotalSeconds;
                    }

                    ctrlProjInfo.Add(new KosPlay.VisualStudio.BuildTimer.Controls.ProjectInfo{
                        startTime = startTimeSecs,
                        endTime = endTimeSecs,
                        projectName = projInfo.ProjectName,
                        configuration = projInfo.Configuration,
                        buildSucceeded = projInfo.BuildSucceeded,
                        toolTip = BuildInfoUtils.CreateToolTipText(projInfo)
                    });
                }
                BuildGraphChart.ChartData = ctrlProjInfo;
            }
        }

        private void DManager_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            var dx = e.NewSize.Width - e.PreviousSize.Width;

            if (!this.timelineAnchorable.IsFloating)
            {
                if (e.PreviousSize.Width > 0.0)
                {
                    double newWidth = Math.Max(0.0, this.timelineAnchorablePane.DockWidth.Value + dx);
                    this.timelineAnchorablePane.DockWidth = new GridLength(newWidth, GridUnitType.Pixel);
                }
                
                this.timelineAnchorablePane.DockHeight = new GridLength(e.NewSize.Height-10, GridUnitType.Pixel);
            }

        }

        public void Dispose()
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            if (m_buildInfoExtractor != null)
                m_buildInfoExtractor.BuildInfoUpdated -= OnBuildInfoUpdated;
            WinFormChartCtrl.ZoomLevelChanged -= OnZoomLevelChanged;
            m_disposed = true;
            UnsubscribeFromThemeChanges();
        }
        private bool m_themeSubscribed;
        private bool m_disposed;
        private readonly BuildTimerWindowPane m_windowPane;
        private readonly ViewModel m_viewModel;
        private IBuildInfoExtractionStrategy m_buildInfoExtractor;

    }
}
