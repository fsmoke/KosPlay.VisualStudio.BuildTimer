using System;
using System.Collections.Generic;
using System.Linq;

using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell.Interop;
using Microsoft.VisualStudio.Shell;
using System.Windows.Threading;

namespace KosPlay.VisualStudio.BuildTimer
{
    using ProjectKey = Tuple<string, string>;

    class SDKBasedInfoExtractor : IVsUpdateSolutionEvents2
                                , IBuildInfoExtractionStrategy
                                , IDisposable
    {
        public SDKBasedInfoExtractor(IVsSolutionBuildManager2 buildManager, ILogger logger = null)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            this.m_buildManager = buildManager ?? throw new ArgumentNullException(nameof(buildManager));
            ErrorHandler.ThrowOnFailure(this.m_buildManager.AdviseUpdateSolutionEvents(this, out m_buildEventsCookie));

            this.m_timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            this.m_timer.Tick += this.OnTimerTick;
            this.m_logger = logger;
            this.m_projectBuildInfo = new Dictionary<ProjectKey, ProjectBuildInfo>();
        }

        public List<ProjectBuildInfo> GetBuildProgressInfo()
        {
            List<ProjectBuildInfo> buildInfo = m_projectBuildInfo.Values.ToList();
            if (buildInfo.Count>0)
            {
                DateTime? minStartTime = buildInfo.Min(projectInfo => projectInfo.BuildStartTime);
                // Projects must have non-empty BuildStartTime to be in the list.
                System.Diagnostics.Debug.Assert(minStartTime.HasValue);
                buildInfo.ForEach(projInfo => projInfo.ReferenceTime = minStartTime.Value);
            }

            return buildInfo;
        }

        public event EventHandler BuildInfoUpdated = delegate { };

        public void Dispose()
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            if (disposing)
            {
                this.m_timer.Stop();
                this.m_timer.Tick -= OnTimerTick;
                if (m_buildEventsCookie != 0)
                {
                    m_buildManager.UnadviseUpdateSolutionEvents(m_buildEventsCookie);
                    m_buildEventsCookie = 0;
                }
            }
        }

        int IVsUpdateSolutionEvents.UpdateSolution_Begin(ref int pfCancelUpdate)
        {
            this.m_timer.IsEnabled = true;
            this.m_projectBuildInfo.Clear();
            return VSConstants.S_OK;
        }

        int IVsUpdateSolutionEvents2.UpdateProjectCfg_Begin(IVsHierarchy pHierProj, IVsCfg pCfgProj, IVsCfg pCfgSln, uint dwAction, ref int pfCancel)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            this.LogBuildEvent(pHierProj, pCfgProj, "Build started.");

            if (pHierProj != null && pCfgProj != null)
            {
                pHierProj.GetCanonicalName((uint)VSConstants.VSITEMID.Root, out string canonicalName);
                pHierProj.GetProperty((uint)VSConstants.VSITEMID.Root, (int)__VSHPROPID.VSHPROPID_Name, out object projName);
                pCfgProj.get_DisplayName(out string configName);
                
                var info = new ProjectBuildInfo
                {
                    ProjectName     = projName as string,
                    Configuration   = configName,
                    ProjectId       = m_projectBuildInfo.Count + 1,
                    BuildStartTime  = System.DateTime.Now
                };
                m_projectBuildInfo[new ProjectKey(canonicalName, configName)] = info;
            }
            this.BuildInfoUpdated(this, null);

            return VSConstants.S_OK;
        }

        int IVsUpdateSolutionEvents2.UpdateProjectCfg_Done(IVsHierarchy pHierProj, IVsCfg pCfgProj, IVsCfg pCfgSln, uint dwAction, int fSuccess, int fCancel)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            this.LogBuildEvent(pHierProj, pCfgProj, "Build completed.");
            if (pHierProj != null && pCfgProj != null)
            {
                pHierProj.GetCanonicalName((uint)VSConstants.VSITEMID.Root, out string canonicalName);
                pCfgProj.get_DisplayName(out string configName);
                var info = m_projectBuildInfo[new ProjectKey(canonicalName,configName)];
                info.BuildDuration = System.DateTime.Now - info.BuildStartTime;
                info.BuildSucceeded = (fSuccess!=0);
            }
            this.BuildInfoUpdated(this, null);

            return VSConstants.S_OK;
        }

        int IVsUpdateSolutionEvents.UpdateSolution_Done(int fSucceeded, int fModified, int fCancelCommand)
        {
            this.m_timer.IsEnabled = false;
            return VSConstants.S_OK;
        }

        int IVsUpdateSolutionEvents2.UpdateSolution_StartUpdate(ref int pfCancelUpdate)
        {
            return VSConstants.S_OK;
        }

        int IVsUpdateSolutionEvents2.UpdateSolution_Cancel()
        {
            return VSConstants.S_OK;
        }

        int IVsUpdateSolutionEvents2.OnActiveProjectCfgChange(IVsHierarchy pIVsHierarchy)
        {
            return VSConstants.S_OK;
        }

        int IVsUpdateSolutionEvents2.UpdateSolution_Begin(ref int pfCancelUpdate)
        {
            return VSConstants.S_OK;
        }

        int IVsUpdateSolutionEvents2.UpdateSolution_Done(int fSucceeded, int fModified, int fCancelCommand)
        {
            return VSConstants.S_OK;
        }

        int IVsUpdateSolutionEvents.UpdateSolution_StartUpdate(ref int pfCancelUpdate)
        {
            return VSConstants.S_OK;
        }

        int IVsUpdateSolutionEvents.UpdateSolution_Cancel()
        {
            this.m_timer.IsEnabled = false;
            return VSConstants.S_OK;
        }

        int IVsUpdateSolutionEvents.OnActiveProjectCfgChange(IVsHierarchy pIVsHierarchy)
        {
            return VSConstants.S_OK;
        }

        private void OnTimerTick(Object source, EventArgs e)
        {
            if (this.m_projectBuildInfo!=null)
            {
                foreach (var kv in this.m_projectBuildInfo)
                {
                    ProjectBuildInfo info = kv.Value;
                    if (!info.BuildSucceeded.HasValue)
                    {
                        info.BuildDuration = System.DateTime.Now - info.BuildStartTime.Value;
                    }
                }

                this.BuildInfoUpdated(this, null);
            }
        }

        private void LogBuildEvent(IVsHierarchy pHierProj, IVsCfg pCfgProj, string msg)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            if (m_logger!=null)
            {
                object projName = String.Empty;
                string configName = String.Empty;
                if (pHierProj != null)
                    pHierProj.GetProperty((uint)VSConstants.VSITEMID.Root, (int)__VSHPROPID.VSHPROPID_Name, out projName);
                if (pCfgProj != null)
                    pCfgProj.get_DisplayName(out configName);

                string s = string.Format("{0} - {1}:  {2}", projName as string, configName, msg);
                m_logger.LogMessage(s, LogLevel.UserInfo);
            }
        }

        private Dictionary<ProjectKey, ProjectBuildInfo> m_projectBuildInfo;
        private readonly IVsSolutionBuildManager2 m_buildManager;

        private readonly DispatcherTimer m_timer;
        private uint m_buildEventsCookie;
        private readonly ILogger m_logger;
    }
}
