namespace TagBites.Api
{
    public sealed class MemberCompareResultModel
    {
        public string Signature { get; set; }


        public override string ToString()
        {
            return Signature;
        }
    }
}
