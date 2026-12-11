using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Slavchenkov41Razmerr
{
    public partial class PickupPoint
    {
        public string FullAddress
        {
            get
            {
                return $"{PickupPointindex} г. {PickupPointcity} ул. {PickupPointstreet} {PickupPointhouse}";
            }
        }
    }
}