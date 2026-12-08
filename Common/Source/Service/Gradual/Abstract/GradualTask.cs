using Common.Source.Extension;
using Common.Source.Service.Gradual.Interface;
using Common.Source.Service.Gradual.Metadata;
using System.Runtime.ExceptionServices;

namespace Common.Source.Service.Gradual.Abstract
{
    public abstract class GradualTask : IGradualTask
    {
        public int RetryCount { get; protected set; }

        public ExceptionDispatchInfo? CapturedException { get; protected set; }

        public GradualStatus Status { get; protected set; }

        protected GradualTask() { }

        public void Start()
        {
            if (!Status.IsCreated())
            {
                return;
            }
            CapturedException = default;
            try
            {
                Status = StartOverride();
            }
            catch (Exception exception)
            {
                Status = ExceptionCapture(exception);
            }
        }

        protected virtual GradualStatus StartOverride() => RetryOverride();

        public void Retry()
        {
            if (!Status.IsRunning())
            {
                return;
            }
            CapturedException = default;
            try
            {
                Status = RetryOverride();
            }
            catch (Exception exception)
            {
                Status = ExceptionCapture(exception);
            }
            finally
            {
                RetryCount++;
            }
        }

        protected abstract GradualStatus RetryOverride();

        protected GradualStatus ExceptionCapture(Exception exception, bool isFaulted = default)
        {
            return ExceptionCapture(exception.DispatchCapture(), isFaulted);
        }

        protected GradualStatus ExceptionCapture(ExceptionDispatchInfo? exceptionDispatchInfo = default, bool isFaulted = default)
        {
            if (exceptionDispatchInfo.IsNotNull())
            {
                CapturedException = exceptionDispatchInfo;
            }
            return isFaulted ? GradualStatus.Faulted : GradualStatus.Running;
        }

        public void Cancel()
        {
            if (Status.IsRunnable())
            {
                CancelOverride();
                Status = GradualStatus.Canceled;
            }
        }

        protected virtual void CancelOverride() { }

        public void Refresh()
        {
            RefreshOverride();
            Status = GradualStatus.Created;
            RetryCount = 0;
        }

        protected abstract void RefreshOverride();
    }
}