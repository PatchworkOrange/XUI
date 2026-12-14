namespace XUI.Scheduling;

public partial class XScheduler
{
    private sealed class ApptBox
    {
        public required AppointmentOccurrence Occ;
        public Rectangle Bounds;
        public BoxStyle Style;
        public bool ContinuesBefore;
        public bool ContinuesAfter;

        /// <summary>
        /// Resize handles allowed (start / end edge) — false for clipped pieces.
        /// </summary>
        public bool CanResizeStart;

        public bool CanResizeEnd;
        public bool Vertical; // resize edges are top/bottom (day view) vs left/right (timeline)
    }
}
