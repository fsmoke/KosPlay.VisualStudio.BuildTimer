using System;
using System.Threading;
using System.ComponentModel.Design;

using System.Runtime.InteropServices;

using Microsoft.VisualStudio.Shell.Interop;
using Microsoft.VisualStudio.Shell;
using ErrorHandler = Microsoft.VisualStudio.ErrorHandler;
using Task = System.Threading.Tasks.Task;

namespace KosPlay.VisualStudio.BuildTimer
{
    /// <summary>Registers the build timer tool window and its command.</summary>
    [ProvideToolWindow(typeof(BuildTimerWindowPane), PositionX = 250, PositionY = 250, Width = 160, Height = 180, Transient = true)]
    [ProvideMenuResource(1000, 1)]
    [PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
    [ProvideAutoLoad(UIContextGuids80.SolutionExists, PackageAutoLoadFlags.BackgroundLoad)]
    [Guid("01069CDD-95CE-4620-AC21-DDFF6C57F012")]
    [ProvideBindingPath]
    public class BuildTimerPackage : AsyncPackage, ILogger
    {

        public IBuildInfoExtractionStrategy BuildInfoExtractor { get; private set; }

        public SettingsManager SettingsManager { get; private set; }

        public void LogMessage(string message, LogLevel level)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            if (this.wndPane != null)
            {
                #if DEBUG
                var minLevel = LogLevel.DebugInfo;
                #else
                var minLevel = LogLevel.UserInfo;
                #endif

                if (level >= minLevel)
                {
                    var time = System.DateTime.Now;
                    // Write message to both windows.
                    if (this.wndPane.OutputWindowPane != null)
                        this.wndPane.OutputWindowPane.OutputStringThreadSafe(time + " - " + message + "\n");
                    if (this.wndPane.BuildTimerUICtrl != null)
                        this.wndPane.BuildTimerUICtrl.OutputString(time + " - " + message + "\n");
                }
            }
        }

        public static string GetVersionString()
        {
            return BuildTimerPackage.versionString;
        }

        protected override async Task InitializeAsync(
            CancellationToken cancellationToken,
            IProgress<ServiceProgressData> progress
        )
		{
			await base.InitializeAsync(cancellationToken, progress);

            await JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

            IVsSolutionBuildManager2 buildManager = await GetServiceAsync(typeof(SVsSolutionBuildManager)) as IVsSolutionBuildManager2;
            this.BuildInfoExtractor = new SDKBasedInfoExtractor(buildManager, this);

            this.SettingsManager = new SettingsManager();

            CommandID id = new CommandID(GuidsList.guidClientCmdSet, PkgCmdId.cmdidBuildTimerWindow);
            DefineCommandHandler(new EventHandler(ShowBuildTimerWindow), id);
        }

        internal OleMenuCommand DefineCommandHandler(EventHandler handler, CommandID id)
		{
            ThreadHelper.ThrowIfNotOnUIThread();
			// if the package is zombied, we don't want to add commands
			if (Zombied)
				return null;

			// Make sure we have the service
			if (menuService == null)
			{
				// Get the OleCommandService object provided by the MPF; this object is the one
				// responsible for handling the collection of commands implemented by the package.
				menuService = GetService(typeof(IMenuCommandService)) as OleMenuCommandService;
			}
			OleMenuCommand command = null;
			if (null != menuService)
			{
				// Add the command handler
				command = new OleMenuCommand(handler, id);
				menuService.AddCommand(command);
			}
			return command;
		}

		internal string GetResourceString(string resourceName)
		{
            ThreadHelper.ThrowIfNotOnUIThread();
			string resourceValue;
			IVsResourceManager resourceManager = (IVsResourceManager)GetService(typeof(SVsResourceManager));
			if (resourceManager == null)
			{
				throw new InvalidOperationException("Could not get SVsResourceManager service. Make sure the package is Sited before calling this method");
			}
			Guid packageGuid = GetType().GUID;
			int hr = resourceManager.LoadResourceString(ref packageGuid, -1, resourceName, out resourceValue);
			ErrorHandler.ThrowOnFailure(hr);
			return resourceValue;
		}

        private void ShowBuildTimerWindow(object sender, EventArgs arguments)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            // Get the one (index 0) and only instance of our tool window (if it does not already exist it will get created)
            this.wndPane = FindToolWindow(typeof(BuildTimerWindowPane), 0, true) as BuildTimerWindowPane;
            if (this.wndPane == null)
            {
                throw new COMException("Could not create the Build Timer tool window.");
            }

            IVsWindowFrame frame = this.wndPane.Frame as IVsWindowFrame;
            if (frame == null)
            {
                throw new COMException("Could not get the Build Timer window frame.");
            }
            // Bring the tool window to the front and give it focus
            ErrorHandler.ThrowOnFailure(frame.Show());
        }

        private static string ReadVersion()
        {
            var version = typeof(BuildTimerPackage).Assembly.GetName().Version;
            return string.Format("KosPlay.VisualStudio.BuildTimer {0}.{1}.{2}\n",
                version.Major, version.Minor, version.Build);
        }
        protected override void Dispose(bool disposing)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            if (disposing)
            {
                wndPane?.BuildTimerUICtrl?.Dispose();
                (BuildInfoExtractor as IDisposable)?.Dispose();
                SettingsManager?.Dispose();
            }

            base.Dispose(disposing);
        }
        private OleMenuCommandService menuService;
        private BuildTimerWindowPane wndPane;
        private static readonly string versionString = ReadVersion();
    }
}
