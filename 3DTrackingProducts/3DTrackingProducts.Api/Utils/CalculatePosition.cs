using System.Runtime.Intrinsics.X86;

namespace _3DTrackingProducts.Api.Models
{
    public class CalculatePosition
    {
        public double X_1 { get; set; }
		public double X_2 { get; set; }
		public double LocX { get; set; }
		public double LocY { get; set; }
		public double Xreal { get; set; }
		public double Yreal { get; set; }
		public double XLdireita { get; set; } = 1.75;
        public double XLesquerdo { get; set; } = 5;
        public double YComp { get; set; } = 12.5;
		public int[] Yrssi { get; set; }
		public double[] Yang { get; set; }
		public int[] Yrssi2 { get; set; }
		public double[] Yang2 { get; set; }

        public static CalculatePosition calculate(List<Log> logsFromIPAddress1, List<Log> logsFromIPAddress2, int dist_readers, int real_x, int real_y)
        {
            int rssiInterval = 4;
            int maxRSSI = 0;
            double angle1 = 0;
            double angle2 = 0;
            int[] vecRSSIIPAddress1 = new int[1000];
            int[] vecRSSIIPAddress2 = new int[1000];
            double[] vecAngleIPAddress1 = new double[1000];
            double[] vecAngleIPAddress2 = new double[1000];

            int maxRSSIAux;
            foreach (Log log in logsFromIPAddress1) //vai buscar angulo do log com maior RSSI  //meter no mesmo foreach
            {
                maxRSSIAux = log.RSSI; 
                if (maxRSSIAux > maxRSSI)
                {
                    maxRSSI = maxRSSIAux;
                    angle1 = log.Angle;
                }
            }

            int total = 0;
            double sum = 0;
            int i = 0;
            int aux;
            foreach (Log log in logsFromIPAddress1) 
            {
                aux = log.RSSI;
                if (aux > (maxRSSI - rssiInterval))
                {
                    total++;
                    sum += log.Angle;
                    vecRSSIIPAddress1[i] = (int)log.RSSI;
                    vecAngleIPAddress1[i] = (double)log.Angle;
                }
            }

            if (total != 0)
            {
                angle1 = Math.Round(sum / total, 2);
            }

            foreach (Log log in logsFromIPAddress2) //vai buscar angulo do log com maior RSSI   //Meter no mesmo foreach
            {
                maxRSSIAux = log.RSSI;
                if (maxRSSIAux > maxRSSI)
                {
                    maxRSSI = maxRSSIAux;
                    angle2 = log.Angle;
                }
            }

            total = 0;
            sum = 0;
            i = 0;
            foreach (Log log in logsFromIPAddress2)
            {
                aux = log.RSSI;
                if (aux > (maxRSSI - rssiInterval))
                {
                    total++;
                    sum += log.Angle;
                    vecRSSIIPAddress2[i] = (int)log.RSSI;
                    vecAngleIPAddress2[i] = (double)log.Angle;
                }
            }

            if (total != 0)
            {
                angle2 = Math.Round(sum / total, 2);
            }

            //Definir as posições das antenas
            int x1 = 0;
            int x2 = 0;
            if (dist_readers != 0)
            {
                x1 = -dist_readers / 2;
                x2 = dist_readers / 2;
            }

            //Area da sala ????? porque estes valores
            double XLdireita = 1.75; // (???) posição da antena da direita do ponto 0
            double XLesquerdo = 5; // (???) posição da antena da esquerda do ponto 0
            double Ycomp = 12.5; // comprimento da sala

            double locX = 0; //a distância do ponto 0 nos xx
            double locY = 0; //a distância do ponto 0 nos yy

            //declives das retas
            double a1 = Math.Tan((angle1 + 90) * Math.PI / 180);
            double a2 = Math.Tan((angle2 + 90) * Math.PI / 180);

            if (a1 == a2) //????
            {
                a2 += 0.0001;
            }

            //interseção com o eixo dos yy
            double b1 = -a1 * x1;
            double b2 = -a2 * x2;

            if (a2 != 0 && a1 / a2 != 1)
            {
                locY = (b1 - (a1 / a2) * b2) / (1 - (a1 / a2)); // Yi (distância do zero no eixo dos yy) 

            }

            locX = (locY - b1) / a1; // xi (distância do zero no eixo dos xx

            if (locY < 0) //Yi não pode ser menor que 0 vai obter o valor absoluto
            {
                locY = -locY;
                locX = -locX;
            }

            if (locY > Ycomp)  //se posição nos yy vai meter no comprimento máxima da sala
            {
                locY = Ycomp; 
            }
            if (locX > XLdireita) // se posicao no eixo dos xx for superior ao fundo direito da sala vai meter no maximo á direita
            {
                locX = XLdireita;
            }
            if (locX < -XLesquerdo) // se posicao no eixo dos xx for superior ao fundo esquerdo da sala vai meter no maximo á esquerda 
            {
                locX = -XLesquerdo;
            }

            return new CalculatePosition
            {
                X_1 = x1,
                X_2 = x2,
                LocX = locX,
                LocY = locY,
                Xreal = real_x,
                Yreal = real_y,
                Yrssi = vecRSSIIPAddress1,
                Yang = vecAngleIPAddress1,
                Yrssi2 = vecRSSIIPAddress2,
                Yang2 = vecAngleIPAddress2,
            };
		}
    }
}
