using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace EmailSenderWPF
{
    internal class CircleWatcher
    {
        DispatcherTimer timer = new DispatcherTimer();

        public event EventHandler tick;
        
        public CircleWatcher() 
        {
            timer.Interval = TimeSpan.FromSeconds(5); // Интервал 5 секунд
            // Запускаем таймер
            timer.Start();
            timer.Tick += tick;
        }
    }
}
