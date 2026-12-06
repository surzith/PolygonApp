#nullable disable
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PolygonApp
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    // What a click on the drawing area does at the moment.
    internal enum Mode
    {
        None,
        CreatePolygon,
        ContainmentTest,
        PlaceRectangle
    }

    // A Panel with double buffering switched on, so the drawing does not flicker.
    internal sealed class DrawingCanvas : Panel
    {
        public DrawingCanvas()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }
    }

    internal sealed class MainForm : Form
    {
        // Rectangle rule: it sits on the clicked edge, centred on the edge's midpoint,
        // 80% as long as the edge (never longer than 100 px) and 35 px deep.
        // It starts 2 px inside the edge so its border does not cover the polygon's border.
        private const float RectLengthRatio = 0.8f;
        private const float RectMaxLength = 100f;
        private const float RectDepth = 35f;
        private const float RectGap = 2f;

        // How close (in pixels) a click must be to an edge to count as clicking that edge.
        private const float EdgeClickTolerance = 10f;

        private const float VertexRadius = 4f;

        private readonly DrawingCanvas canvas = new DrawingCanvas();
        private readonly List<PointF> vertices = new List<PointF>();
        private bool polygonClosed;
        private PointF[] placedRectangle;   // its 4 corners, or null when there is no rectangle
        private Mode mode = Mode.None;
        private Point mousePosition;

        public MainForm()
        {
            Text = "Polygon Drawing and Containment Application";
            Font = new Font("Microsoft Sans Serif", 8.25f);
            ClientSize = new Size(884, 590);
            StartPosition = FormStartPosition.CenterScreen;

            AddButton("Create Polygon", 20, 150, CreatePolygonButton_Click);
            AddButton("Containment Test", 190, 150, ContainmentTestButton_Click);
            AddButton("Place Rectangle", 360, 150, PlaceRectangleButton_Click);
            AddButton("Clear", 530, 100, ClearButton_Click);

            canvas.SetBounds(20, 80, 840, 500);
            canvas.BackColor = Color.White;
            canvas.BorderStyle = BorderStyle.FixedSingle;
            canvas.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            canvas.Paint += Canvas_Paint;
            canvas.MouseDown += Canvas_MouseDown;
            canvas.MouseMove += Canvas_MouseMove;
            Controls.Add(canvas);
        }

        private void AddButton(string text, int left, int width, EventHandler onClick)
        {
            var button = new Button { Text = text };
            button.SetBounds(left, 20, width, 38);
            button.Click += onClick;
            Controls.Add(button);
        }

        // ---------------- Buttons ----------------

        private void CreatePolygonButton_Click(object sender, EventArgs e)
        {
            ClearDrawing();
            SetMode(Mode.CreatePolygon);
            MessageBox.Show("CREATE POLYGON MODE\n\nLeft-click to add polygon vertices.\nRight-click to close the polygon.");
        }

        private void ContainmentTestButton_Click(object sender, EventArgs e)
        {
            if (!CheckPolygonExists()) return;
            SetMode(Mode.ContainmentTest);
            MessageBox.Show("CONTAINMENT TEST MODE\n\nClick anywhere in the drawing area.");
        }

        private void PlaceRectangleButton_Click(object sender, EventArgs e)
        {
            if (!CheckPolygonExists()) return;
            SetMode(Mode.PlaceRectangle);
            MessageBox.Show("RECTANGLE PLACEMENT MODE\n\nClick on any polygon edge to place a rectangle.");
        }

        private void ClearButton_Click(object sender, EventArgs e)
        {
            ClearDrawing();
            SetMode(Mode.None);
        }

        private bool CheckPolygonExists()
        {
            if (polygonClosed) return true;
            MessageBox.Show("Please create a polygon first.");
            return false;
        }

        private void ClearDrawing()
        {
            vertices.Clear();
            polygonClosed = false;
            placedRectangle = null;
        }

        private void SetMode(Mode newMode)
        {
            mode = newMode;
            canvas.Cursor = newMode == Mode.None ? Cursors.Default : Cursors.Cross;
            canvas.Refresh();   // redraw now, before any message box appears
        }

        // ---------------- Mouse ----------------

        private void Canvas_MouseDown(object sender, MouseEventArgs e)
        {
            if (mode == Mode.CreatePolygon)
            {
                if (e.Button == MouseButtons.Left)
                {
                    vertices.Add(e.Location);
                    canvas.Invalidate();
                }
                else if (e.Button == MouseButtons.Right)
                {
                    ClosePolygon();
                }
            }
            else if (mode == Mode.ContainmentTest && e.Button == MouseButtons.Left)
            {
                bool inside = Geometry.IsPointInPolygon(vertices, e.Location);
                MessageBox.Show(inside ? "Point is inside the polygon." : "Point is outside the polygon.");
            }
            else if (mode == Mode.PlaceRectangle && e.Button == MouseButtons.Left)
            {
                PlaceRectangle(e.Location);
            }
        }

        private void Canvas_MouseMove(object sender, MouseEventArgs e)
        {
            mousePosition = e.Location;
            if (mode == Mode.CreatePolygon && vertices.Count > 0)
                canvas.Invalidate();   // move the dashed line that follows the mouse
        }

        private void ClosePolygon()
        {
            if (vertices.Count < 3)
            {
                MessageBox.Show("A polygon needs at least 3 vertices.");
                return;
            }
            polygonClosed = true;
            SetMode(Mode.None);
            MessageBox.Show("Polygon created successfully.");
        }

        private void PlaceRectangle(PointF click)
        {
            float distance;
            int edge = Geometry.FindNearestEdge(vertices, click, out distance);
            if (edge < 0 || distance > EdgeClickTolerance)
            {
                MessageBox.Show("Please click closer to a polygon edge.");
                return;   // stay in this mode so the user can try again
            }

            PointF a = vertices[edge];
            PointF b = vertices[(edge + 1) % vertices.Count];
            float length = Math.Min(Geometry.Distance(a, b) * RectLengthRatio, RectMaxLength);

            placedRectangle = Geometry.RectangleOnEdge(vertices, edge, length, RectDepth, RectGap);
            SetMode(Mode.None);   // one rectangle per press of the button
        }

        // ---------------- Drawing ----------------

        private void Canvas_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (vertices.Count == 0) return;

            PointF[] points = vertices.ToArray();

            if (polygonClosed)
            {
                // Finished polygon: light green fill, green border.
                using (var fill = new SolidBrush(Color.FromArgb(50, Color.LightGreen)))
                using (var border = new Pen(Color.Green, 2f))
                {
                    g.FillPolygon(fill, points);
                    g.DrawPolygon(border, points);
                }
            }
            else
            {
                // Polygon still being drawn: blue lines, plus a dashed line to the mouse.
                if (points.Length > 1)
                {
                    using (var line = new Pen(Color.Blue, 2f))
                        g.DrawLines(line, points);
                }
                if (mode == Mode.CreatePolygon)
                {
                    using (var dashed = new Pen(Color.Gray, 1f))
                    {
                        dashed.DashStyle = DashStyle.Dash;
                        g.DrawLine(dashed, points[points.Length - 1], mousePosition);
                    }
                }
            }

            if (placedRectangle != null)
            {
                // Placed rectangle: see-through orange fill, red border.
                using (var fill = new SolidBrush(Color.FromArgb(120, Color.Orange)))
                using (var border = new Pen(Color.Red, 2f))
                {
                    g.FillPolygon(fill, placedRectangle);
                    g.DrawPolygon(border, placedRectangle);
                }
            }

            // Red dot on every vertex.
            foreach (PointF p in points)
                g.FillEllipse(Brushes.Red, p.X - VertexRadius, p.Y - VertexRadius, VertexRadius * 2, VertexRadius * 2);
        }
    }

    // The maths, kept separate from the window code.
    internal static class Geometry
    {
        public static float Distance(PointF a, PointF b)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        // Ray casting: imagine a line from the point going right, and count how many
        // polygon edges it crosses. An odd number of crossings means the point is inside.
        public static bool IsPointInPolygon(IList<PointF> polygon, PointF point)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i++)
            {
                PointF a = polygon[i], b = polygon[j];
                if ((a.Y > point.Y) != (b.Y > point.Y) &&
                    point.X < (b.X - a.X) * (point.Y - a.Y) / (b.Y - a.Y) + a.X)
                {
                    inside = !inside;
                }
            }
            return inside;
        }

        // Shortest distance from point p to the line segment a-b.
        public static float DistanceToSegment(PointF p, PointF a, PointF b)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y;
            float t = ((p.X - a.X) * dx + (p.Y - a.Y) * dy) / (dx * dx + dy * dy);
            t = Math.Max(0f, Math.Min(1f, t));
            return Distance(p, new PointF(a.X + t * dx, a.Y + t * dy));
        }

        // Index of the edge nearest to point p. Edge i runs from vertex i to vertex i + 1.
        public static int FindNearestEdge(IList<PointF> polygon, PointF p, out float distance)
        {
            int nearest = -1;
            distance = float.MaxValue;
            for (int i = 0; i < polygon.Count; i++)
            {
                PointF a = polygon[i], b = polygon[(i + 1) % polygon.Count];
                if (Distance(a, b) < 0.5f) continue;   // skip zero-length edges from double clicks
                float d = DistanceToSegment(p, a, b);
                if (d < distance)
                {
                    distance = d;
                    nearest = i;
                }
            }
            return nearest;
        }

        // The 4 corners of a rectangle lying along an edge, centred on the edge's midpoint,
        // on the inside of the polygon.
        public static PointF[] RectangleOnEdge(IList<PointF> polygon, int edgeIndex, float length, float depth, float gap)
        {
            PointF a = polygon[edgeIndex];
            PointF b = polygon[(edgeIndex + 1) % polygon.Count];
            float edgeLength = Distance(a, b);

            float ux = (b.X - a.X) / edgeLength, uy = (b.Y - a.Y) / edgeLength;   // along the edge
            float nx = -uy, ny = ux;                                              // across the edge
            var mid = new PointF((a.X + b.X) / 2f, (a.Y + b.Y) / 2f);

            // Make "across" point into the polygon: if a point just beside the midpoint is outside, flip it.
            if (!IsPointInPolygon(polygon, new PointF(mid.X + nx * 2f, mid.Y + ny * 2f)))
            {
                nx = -nx;
                ny = -ny;
            }

            float half = length / 2f;
            var p1 = new PointF(mid.X - ux * half + nx * gap, mid.Y - uy * half + ny * gap);
            var p2 = new PointF(mid.X + ux * half + nx * gap, mid.Y + uy * half + ny * gap);
            var p3 = new PointF(p2.X + nx * depth, p2.Y + ny * depth);
            var p4 = new PointF(p1.X + nx * depth, p1.Y + ny * depth);
            return new[] { p1, p2, p3, p4 };
        }
    }
}
