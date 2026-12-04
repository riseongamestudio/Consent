using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.UIElements;

namespace RiseOn.Consent.Tests {
    internal sealed class NoticeProbeView : ConsentNoticeView {
        internal static NoticeProbeView instance;
        internal static CancellationToken canceled;
        internal static ConsentNotice notice;
        internal static UniTaskCompletionSource done;

        public override UniTask ShowAsync(ConsentNotice notice, CancellationToken cancellationToken) {
            instance = this;
            canceled = cancellationToken;
            NoticeProbeView.notice = notice;
            Document.rootVisualElement.Add(new Label(notice.Title));
            done = new UniTaskCompletionSource();
            return done.Task.AttachExternalCancellation(cancellationToken);
        }
    }
}