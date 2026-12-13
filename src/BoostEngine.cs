using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace FastBoost
{
    internal static class BoostEngine
    {
        private const uint ACCESS = Native.PROCESS_SET_INFORMATION | Native.PROCESS_QUERY_INFORMATION | Native.PROCESS_SET_QUOTA;

        public static uint PriorityFromName(string name)
        {
            if (name == "高") return Native.HIGH_PRIORITY_CLASS;
            if (name == "高于正常") return Native.ABOVE_NORMAL_PRIORITY_CLASS;
            return Native.NORMAL_PRIORITY_CLASS;
        }

        public static string PriorityToName(uint pc)
        {
            if (pc == Native.HIGH_PRIORITY_CLASS) return "高";
            if (pc == Native.ABOVE_NORMAL_PRIORITY_CLASS) return "高于正常";
            if (pc == Native.NORMAL_PRIORITY_CLASS) return "普通";
            if (pc == Native.BELOW_NORMAL_PRIORITY_CLASS) return "低于正常";
            if (pc == Native.IDLE_PRIORITY_CLASS) return "空闲";
            if (pc == Native.REALTIME_PRIORITY_CLASS) return "实时";
            return "未知";
        }

        public static string Apply(Process p, AppRule rule, bool highPerfOverlay)
        {
            StringBuilder log = new StringBuilder();
            IntPtr h = Native.OpenProcess(ACCESS, false, p.Id);
            if (h == IntPtr.Zero)
            {
                log.AppendLine("  × 打开进程失败（" + Native.LastError() + "），请用管理员身份运行本程序");
                return log.ToString();
            }

            try
            {
                uint cls = PriorityFromName(rule.Priority);
                if (Native.SetPriorityClass(h, cls))
                    log.AppendLine("  √ CPU 优先级 → " + PriorityToName(cls));
                else
                    log.AppendLine("  × CPU 优先级设置失败（" + Native.LastError() + "）");

                long mask = ParseMask(rule.AffinityMask);
                if (mask != 0)
                {
                    if (Native.SetProcessAffinityMask(h, new IntPtr(mask)))
                        log.AppendLine("  √ CPU 亲和性 → " + MaskToText(mask));
                    else
                        log.AppendLine("  × CPU 亲和性设置失败（" + Native.LastError() + "），可能超出系统允许的核心范围");
                }
                else
                {
                    log.AppendLine("  · CPU 亲和性：未限制（使用全部核心）");
                }

                if (rule.IoHigh)
                {
                    int io = 3;
                    int rc = Native.NtSetInformationProcess(h, Native.ProcessIoPriority, ref io, 4);
                    if (rc == 0) log.AppendLine("  √ IO 优先级 → 高");
                    else log.AppendLine("  × IO 优先级设置失败（NTSTATUS " + rc.ToString("X8") + "），部分系统不支持");
                }

                if (rule.NoPowerThrottle)
                {
                    Native.PROCESS_POWER_THROTTLING_STATE st = new Native.PROCESS_POWER_THROTTLING_STATE();
                    st.Version = Native.POWER_THROTTLING_VERSION;
                    st.ControlMask = Native.POWER_THROTTLING_EXECUTION_SPEED;
                    st.StateMask = 0;
                    if (Native.SetProcessInformation(h, Native.PROCESS_INFORMATION_CLASS_POWER_THROTTLING, ref st, Marshal.SizeOf(typeof(Native.PROCESS_POWER_THROTTLING_STATE))))
                        log.AppendLine("  √ 已关闭 Windows 电源节流（Power Throttling）");
                    else
                        log.AppendLine("  × 关闭电源节流失败（" + Native.LastError() + "），需 Win10 1709 以上");
                }

                if (rule.TrimWorkingSet)
                {
                    if (Native.EmptyWorkingSet(h))
                        log.AppendLine("  √ 已清理内存工作集");
                    else
                        log.AppendLine("  × 内存工作集清理失败（" + Native.LastError() + "）");
                }

                if (!string.IsNullOrEmpty(rule.Note))
                    log.AppendLine("  · 备注：" + rule.Note);
            }
            finally
            {
                Native.CloseHandle(h);
            }

            if (rule.KeepAwake)
            {
                uint prev = Native.SetThreadExecutionState(Native.ES_CONTINUOUS | Native.ES_SYSTEM_REQUIRED);
                if (prev != 0) log.AppendLine("  √ 加速期间阻止系统睡眠 / 熄屏");
                else log.AppendLine("  × 阻止睡眠失败（" + Native.LastError() + "）");
            }

            if (highPerfOverlay)
            {
                Guid g = Native.HighPerformanceOverlay;
                uint rc = Native.PowerSetActiveOverlayScheme(ref g);
                if (rc == 0) log.AppendLine("  √ 全局电源已切到「高性能」覆盖");
                else log.AppendLine("  × 高性能电源覆盖设置失败（返回 " + rc + "）");
            }

            log.AppendLine("  · 完成：" + rule.Name + "（PID " + p.Id + "）");
            return log.ToString();
        }

        public static void ReleaseKeepAwake()
        {
            Native.SetThreadExecutionState(Native.ES_CONTINUOUS);
        }

        public static void ReleaseHighPerf()
        {
            Native.PowerSetActiveOverlaySchemeNull(IntPtr.Zero);
        }

        public static long ParseMask(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            string t = s.Trim();
            try
            {
                if (t.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) return Convert.ToInt64(t.Substring(2), 16);
                return Convert.ToInt64(t, 10);
            }
            catch (Exception)
            {
                return 0;
            }
        }

        public static string MaskToText(long mask)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < 64; i++)
            {
                if ((mask & (1L << i)) != 0)
                {
                    if (sb.Length > 0) sb.Append(",");
                    sb.Append("CPU" + i);
                }
            }
            if (sb.Length == 0) return "无";
            return sb.ToString();
        }
    }
}
