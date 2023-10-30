using System;
using System.Drawing;
using System.Reflection;
using _3DTrackingProducts.Api.Core;
using _3DTrackingProducts.Api.Dtos;
using _3DTrackingProducts.Api.Migrations;
using Azure;
using Microsoft.AspNetCore.Rewrite;
using Microsoft.EntityFrameworkCore.Metadata.Internal;

namespace _3DTrackingProducts.Api.Models
{
    public class Calculate3DPosition
    {
        class Point
        {
            public double X { get; set; }
            public double Y { get; set; }
        }

        class Circle
        {
            public Point Center { get; set; }
            public double Radius { get; set; }
        }

        private static Point[] FindCircleIntersection(Circle circle1, Circle circle2)
        {
            double d = Math.Sqrt(Math.Pow(circle1.Center.X - circle2.Center.X, 2) + Math.Pow(circle1.Center.Y - circle2.Center.Y, 2));

            if (d > circle1.Radius + circle2.Radius)
                return null; // No intersection
            else if (d < Math.Abs(circle1.Radius - circle2.Radius))
                return null; // Completely contained
            else if (d == 0 && circle1.Radius == circle2.Radius)
                return null; // Circles are coincident

            double a = (Math.Pow(circle1.Radius, 2) - Math.Pow(circle2.Radius, 2) + Math.Pow(d, 2)) / (2 * d);
            double h = Math.Sqrt(Math.Pow(circle1.Radius, 2) - Math.Pow(a, 2));

            double x2 = circle1.Center.X + a * (circle2.Center.X - circle1.Center.X) / d;
            double y2 = circle1.Center.Y + a * (circle2.Center.Y - circle1.Center.Y) / d;

            Point intersection1 = new Point
            {
                X = x2 + h * (circle2.Center.Y - circle1.Center.Y) / d,
                Y = y2 - h * (circle2.Center.X - circle1.Center.X) / d
            };

            Point intersection2 = new Point
            {
                X = x2 - h * (circle2.Center.Y - circle1.Center.Y) / d,
                Y = y2 + h * (circle2.Center.X - circle1.Center.X) / d
            };

            return new Point[] { intersection1, intersection2 };
        }

        public static Position3DDto GetXYZPosition(float x1, float y1, float x2, float y2, float distance1,float distance2, float distance3)
        {
            PointF int1 = new PointF(); //interseção 1
            PointF int2 = new PointF(); //interceção 2 //apenas uma é válida
            double h = new double();

            float relative_X1 = 0;
            float relative_Y1 = 0;
            float relative_X2 = Math.Abs(x2 - x1);
            float relative_Y2 = Math.Abs(y2 - y1);

            var point1 = new Point{ X = relative_X1, Y = relative_Y1 };
            var circle1 = new Circle { Center = point1, Radius = distance1 };
            var point2 = new Point { X = relative_X2, Y = relative_Y2 };
            var circle2 = new Circle { Center = point2, Radius = distance2 };

            var intPoint = FindCircleIntersection(circle1, circle2);

            //pontos dummy 
            //tag1-> (4,1) r->4
            //tag2-> (10,1) r=3.5

            var relIntX = new double();
            var relIntY = new double();

            if (int1.Y > int2.Y)
            {
                relIntX = int1.X;
                relIntY = int1.Y;
            }
            else
            {
                relIntX = int2.X;
                relIntY = int2.Y;
            }

            //var relIntX = int1.X > int2.X ? int1.X : int2.X;
            //var relIntY = int1.X > int2.X ? int1.Y : int2.Y;
            //double dx = 4.0; //Translação nos xx
            //double dy = 3.0; //Translação nos yy

            double dx = x1;
            double dy = y1;

            

            var cx0Abs = x1;
            var cy0Abs = y1;
            var cx1Abs = x2;
            var cy1Abs = y2;

            float left = cy0Abs - cy1Abs;
            float right = cx0Abs - cx1Abs;

            float m = left / right; //Declive
            var gamma = new double();
            if (m == 0)
            {
                gamma = 0;
            }
            else if (m < 0)
            {
                gamma = -Math.Atan2(dy, dx); //Gamma
            }
            else if (m > 0)
            {
                gamma = Math.Atan2(dy, dx); //Gamma
            }

            //double gamma = Math.Atan2(dy, dx);

            var absIntX = new double();
            var absIntY = new double();

            GetAbsoluteIntersection(relIntX, relIntY, dx, dy, gamma, out absIntX, out absIntY);
            double zCoordenate = GetZCoordenate(h, distance3);

            return new Position3DDto()
            {
                AbsTagX = absIntX,
                AbsTagY = absIntY,
                AbsTagZ = zCoordenate,
                RelTagX = relative_X1,
                RelTagY = relative_Y1,
                Distance1 = distance1,
                Distance2 = distance2,
                Distance3 = distance3
            };
        }

        private static void GetAbsoluteIntersection(double xA, double yA, double dx, double dy, double gamma, out double xA_Abs, out double yA_Abs)
        {
            // Calculate the distance d from A to the relative point
            double d = Math.Sqrt(dx * dx + dy * dy);

            // Calculate the absolute position (xC, yC)
            xA_Abs = xA + d * Math.Cos(gamma);
            yA_Abs = yA + d * Math.Sin(gamma);
        }

        private static double GetZCoordenate(double h, double distance3)
        {
            return Math.Sqrt((distance3 * distance3) - (h * h));
        }

        private static double DistanceBetween2Points(double x1, double y1, double x2, double y2) {
            return Math.Sqrt((Math.Pow(x1 - x2, 2) + Math.Pow(y1 - y2, 2)));
        }

        public static Position3DDto GetPositionAbsolute(ControlTag epc1, float distance1, ControlTag epc2, float distance2, Tag epc3, float distanceHeight)
        {
            //get position x,y for epc1 and epc2
            float epc1X = (float) epc1.PositionX;
            float epc1Y = (float) epc1.PositionY;

            float epc2X = (float) epc2.PositionX;
            float epc2Y = (float) epc2.PositionY;

            //with position get x,y,z and save that position for epc3 in db

            //position3DDto = GetXYZPosition(epc1X, epc1Y, epc2X, epc2Y, distance1, distance2, distanceHeight);

            PointF int1 = new PointF(); //interseção 1
            PointF int2 = new PointF(); //interceção 2 //apenas uma é válida
            double h = new double();

            float relative_X1 = 0;
            float relative_Y1 = 0;
            float relative_X2 = 0;
            float relative_Y2 = 0;

            GetRelativePosition(epc2X, epc2Y, epc1X, epc1Y, out relative_X2, out relative_Y2);

            var point1 = new Point { X = relative_X1, Y = relative_Y1 };
            var circle1 = new Circle { Center = point1, Radius = distance1 };
            var point2 = new Point { X = relative_X2, Y = relative_Y2 };
            var circle2 = new Circle { Center = point2, Radius = distance2 };

            var intPoint = FindCircleIntersection(circle1, circle2);

            double relIntX, relIntY;

            int higherYIndex = (intPoint[0].Y > intPoint[1].Y) ? 0 : 1;
            relIntX = intPoint[higherYIndex].X;
            relIntY = intPoint[higherYIndex].Y;

            double dx = epc1X;
            double dy = epc1Y;

            var relativePoint = new Point { X = relIntX, Y = relIntY };
            var absolutePoint = GetAbsolutePosition(relativePoint, dx, dy);

            //float left = cy0Abs - cy1Abs;
            //float right = cx0Abs - cx1Abs;
            //float left = 0;
            //float right = 0;

            //float m = left / right; //Declive
            //double gamma = (m == 0) ? 0 : ((m < 0) ? -Math.Atan2(dy, dx) : Math.Atan2(dy, dx));

            ////double gamma = Math.Atan2(dy, dx);

            //var absIntX = new double();
            //var absIntY = new double();

            //GetAbsoluteIntersection(relIntX, relIntY, dx, dy, gamma, out absIntX, out absIntY);
            double zCoordenate = GetZCoordenate(h, distanceHeight);

            return new Position3DDto()
            {
                AbsTagX = absolutePoint.X,
                AbsTagY = absolutePoint.Y,
                AbsTagZ = zCoordenate,
                RelTagX = relativePoint.X,
                RelTagY = relativePoint.Y,
                Distance1 = distance1,
                Distance2 = distance2,
                Distance3 = distanceHeight
            };
        }

        private static void GetRelativePosition(float absX, float absY, float refX, float refY, out float relX, out float relY)
        {
            relX = absX - refX;
            relY = absY - refY;
        }

        private static Point GetAbsolutePosition(Point referencePoint, double dx, double dy)
        {
            Point absolutePosition = new Point
            {
                X = referencePoint.X + dx,
                Y = referencePoint.Y + dy
            };
            return absolutePosition;
        }
    }

}

