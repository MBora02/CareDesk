using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace CareDesk.DataAccess.Context
{
    public interface IDbConnectionFactory
    {
        IDbConnection CreateConnection();
    }
}
