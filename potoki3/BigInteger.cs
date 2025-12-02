using System;

namespace ThreadTasks
{
    public class BigInteger
    {
        private string value;

        public BigInteger(int n)
        {
            value = n.ToString();
        }

        public BigInteger(string s)
        {
            value = s;
        }

        public static BigInteger operator *(BigInteger a, int b)
        {
            return new BigInteger((long.Parse(a.value) * b).ToString());
        }

        public override string ToString()
        {
            return value;
        }
    }
}