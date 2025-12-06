using System;
using System.Windows;
using System.Windows.Media.Media3D;
using System.Collections.Generic;
using HelixToolkit.Wpf;
using System.Windows.Media;

namespace ChessPawnApp
{
    public partial class MainWindow : Window
    {
        private MeshGeometry3D pawnMesh;
        private List<Point3D> testPoints = new List<Point3D>();
        private List<SphereVisual3D> pointVisuals = new List<SphereVisual3D>();

        public MainWindow()
        {
            InitializeComponent();
            LoadPawn();
        }

        private void LoadPawn()
        {
            var pawnBuilder = new MeshBuilder();

            // Основание (нижний эллипсоид)
            double baseRadius = 0.8;
            double baseHeight = 0.3;
            pawnBuilder.AddEllipsoid(new Point3D(0, 0, baseHeight / 2),
                                      baseRadius, baseRadius, baseHeight);

            // Тело (цилиндрическая часть)
            double bodyRadius = 0.5;
            double bodyHeight = 1.0;
            pawnBuilder.AddCylinder(new Point3D(0, 0, baseHeight),
                                    new Point3D(0, 0, baseHeight + bodyHeight),
                                    bodyRadius, 20, false, true);

            // Голова (верхний эллипсоид)
            double headRadius = 0.7;
            double headHeight = 0.6;
            pawnBuilder.AddEllipsoid(new Point3D(0, 0, baseHeight + bodyHeight + headHeight / 2),
                                      headRadius, headRadius, headHeight);

            // Шарик наверху (декоративный элемент)
            double ballRadius = 0.2;
            double ballHeight = headHeight / 2;
            pawnBuilder.AddSphere(new Point3D(0, 0, baseHeight + bodyHeight + headHeight + ballRadius),
                                   ballRadius);

            pawnMesh = pawnBuilder.ToMesh();

            // Очищаем предыдущую визуализацию
            pawnVisual.Children.Clear();

            // Добавляем 3D модель пешки
            var pawnModel = new GeometryModel3D
            {
                Geometry = pawnMesh,
                Material = new DiffuseMaterial(Brushes.SaddleBrown),
                BackMaterial = new DiffuseMaterial(Brushes.SaddleBrown)
            };

            pawnVisual.Children.Add(new ModelVisual3D { Content = pawnModel });
        }

        private void BtnAddPoints_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var point1 = new Point3D(
                    double.Parse(txtX1.Text),
                    double.Parse(txtY1.Text),
                    double.Parse(txtZ1.Text));

                var point2 = new Point3D(
                    double.Parse(txtX2.Text),
                    double.Parse(txtY2.Text),
                    double.Parse(txtZ2.Text));

                var point3 = new Point3D(
                    double.Parse(txtX3.Text),
                    double.Parse(txtY3.Text),
                    double.Parse(txtZ3.Text));

                testPoints.Clear();

                testPoints.Add(point1);
                testPoints.Add(point2);
                testPoints.Add(point3);

                // Удаляем старые визуализации точек
                foreach (var visual in pointVisuals)
                    viewport.Children.Remove(visual);

                pointVisuals.Clear();

                // Добавляем новые точки на сцену
                var colors = new[] { Colors.Red, Colors.Green, Colors.Blue };
                for (int i = 0; i < testPoints.Count; i++)
                {
                    var sphere = new SphereVisual3D
                    {
                        Center = testPoints[i],
                        Radius = 0.05,
                        Fill = new SolidColorBrush(colors[i])
                    };
                    pointVisuals.Add(sphere);
                    viewport.Children.Add(sphere);
                }

                txtStatus.Text = $"Добавлено {testPoints.Count} точек";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка ввода: {ex.Message}");
            }
        }

        private void BtnCheckPoints_Click(object sender, RoutedEventArgs e)
        {
            if (pawnMesh == null || testPoints.Count == 0)
            {
                txtStatus.Text = "Сначала загрузите пешку и добавьте точки";
                return;
            }

            txtResults.Text = "Результаты проверки точек:\n";
            txtResults.Text += "===========================\n";

            for (int i = 0; i < testPoints.Count; i++)
            {
                bool isInside = IsPointInsidePawn(testPoints[i]);
                string status = isInside ? "ВНУТРИ" : "СНАРУЖИ";
                txtResults.Text += $"Точка {i + 1} ({testPoints[i].X:F2}, {testPoints[i].Y:F2}, {testPoints[i].Z:F2}): {status}\n";
            }

            txtStatus.Text = "Проверка завершена";
        }

        private bool IsPointInsidePawn(Point3D point)
        {
            // 1. Проверка основания (эллипсоид)
            Point3D baseCenter = new Point3D(0, 0, 0.15);
            double baseValue = HeaviSideEllipsoid(point, baseCenter, 0.8, 0.8, 0.15);
            bool inBase = baseValue > 0;

            // 2. Проверка тела (цилиндр)
            double bodyValue = HeaviSideCilinder(point, 0.5, 0.3, 1.3);
            bool inBody = bodyValue > 0;

            // 3. Проверка головы (эллипсоид)
            Point3D headCenter = new Point3D(0, 0, 1.6);
            double headValue = HeaviSideEllipsoid(point, headCenter, 0.7, 0.7, 0.3);
            bool inHead = headValue > 0;

            // 4. Проверка шарика (сфера)
            Point3D ballCenter = new Point3D(0, 0, 1.9);
            double ballValue = HeaviSideEllipsoid(point, ballCenter, 0.2, 0.2, 0.2);
            bool inBall = ballValue > 0;

            return inBase || inBody || inHead || inBall;
        }

        private double HeaviSideEllipsoid(Point3D point, Point3D center, double a, double b, double c)
        {
            double value = Math.Pow(point.X - center.X, 2) / (a * a)
                         + Math.Pow(point.Y - center.Y, 2) / (b * b)
                         + Math.Pow(point.Z - center.Z, 2) / (c * c);

            return Heaviside(1 - value);
        }

        private double HeaviSideCilinder(Point3D point, double radius, double bottomZ, double topZ)
        {
            double radialValue = Heaviside(1 - (point.X * point.X + point.Y * point.Y) / (radius * radius));

            // Условие по высоте снизу
            double bottomValue = Heaviside(point.Z - bottomZ);

            // Условие по высоте сверху (обратное)
            double topValue = Heaviside(topZ - point.Z);

            // Точка внутри = внутри по радиусу И между bottomZ И topZ
            return radialValue * bottomValue * topValue;
        }

        private double Heaviside(double x) => x >= 0 ? 1 : 0;

        private void BtnClearPoints_Click(object sender, RoutedEventArgs e)
        {
            // Удаляем визуализации точек
            foreach (var visual in pointVisuals)
                viewport.Children.Remove(visual);

            pointVisuals.Clear();
            testPoints.Clear();

            // Очищаем поля ввода
            txtX1.Text = "0"; txtY1.Text = "0"; txtZ1.Text = "0";
            txtX2.Text = "0,5"; txtY2.Text = "0,5"; txtZ2.Text = "0,5";
            txtX3.Text = "0"; txtY3.Text = "0"; txtZ3.Text = "2";

            txtResults.Text = "";
            txtStatus.Text = "Точки очищены";
        }
    }
}