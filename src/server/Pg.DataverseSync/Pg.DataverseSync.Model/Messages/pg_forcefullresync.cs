#pragma warning disable CS1591

namespace Pg.DataverseSync.Model
{
	
	
	[System.Runtime.Serialization.DataContractAttribute(Namespace="http://schemas.microsoft.com/xrm/2011/new/")]
	[Microsoft.Xrm.Sdk.Client.RequestProxyAttribute("pg_forcefullresync")]
	public partial class pg_forcefullresyncRequest : Microsoft.Xrm.Sdk.OrganizationRequest
	{
		
		public static class Fields
		{
			public const string pg_forcefullresyncrequest = "pg_forcefullresyncrequest";
		}
		
		public const string ActionLogicalName = "pg_forcefullresync";
		
		public string pg_forcefullresyncrequest
		{
			get
			{
				if (this.Parameters.Contains("pg_forcefullresyncrequest"))
				{
					return ((string)(this.Parameters["pg_forcefullresyncrequest"]));
				}
				else
				{
					return default(string);
				}
			}
			set
			{
				this.Parameters["pg_forcefullresyncrequest"] = value;
			}
		}
		
		public pg_forcefullresyncRequest()
		{
			this.RequestName = "pg_forcefullresync";
			this.pg_forcefullresyncrequest = default(string);
		}
	}
	
	[System.Runtime.Serialization.DataContractAttribute(Namespace="http://schemas.microsoft.com/xrm/2011/new/")]
	[Microsoft.Xrm.Sdk.Client.ResponseProxyAttribute("pg_forcefullresync")]
	public partial class pg_forcefullresyncResponse : Microsoft.Xrm.Sdk.OrganizationResponse
	{
		
		public static class Fields
		{
			public const string pg_forcefullresyncresponse = "pg_forcefullresyncresponse";
		}
		
		public const string ActionLogicalName = "pg_forcefullresync";
		
		public pg_forcefullresyncResponse()
		{
		}
		
		public string pg_forcefullresyncresponse
		{
			get
			{
				if (this.Results.Contains("pg_forcefullresyncresponse"))
				{
					return ((string)(this.Results["pg_forcefullresyncresponse"]));
				}
				else
				{
					return default(string);
				}
			}
			set
			{
				this.Results["pg_forcefullresyncresponse"] = value;
			}
		}
	}
}
#pragma warning restore CS1591
