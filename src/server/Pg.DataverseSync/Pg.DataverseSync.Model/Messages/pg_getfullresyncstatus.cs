#pragma warning disable CS1591

namespace Pg.DataverseSync.Model
{
	
	
	[System.Runtime.Serialization.DataContractAttribute(Namespace="http://schemas.microsoft.com/xrm/2011/new/")]
	[Microsoft.Xrm.Sdk.Client.RequestProxyAttribute("pg_getfullresyncstatus")]
	public partial class pg_getfullresyncstatusRequest : Microsoft.Xrm.Sdk.OrganizationRequest
	{
		
		public static class Fields
		{
			public const string pg_getfullresyncstatusrequest = "pg_getfullresyncstatusrequest";
		}
		
		public const string ActionLogicalName = "pg_getfullresyncstatus";
		
		public string pg_getfullresyncstatusrequest
		{
			get
			{
				if (this.Parameters.Contains("pg_getfullresyncstatusrequest"))
				{
					return ((string)(this.Parameters["pg_getfullresyncstatusrequest"]));
				}
				else
				{
					return default(string);
				}
			}
			set
			{
				this.Parameters["pg_getfullresyncstatusrequest"] = value;
			}
		}
		
		public pg_getfullresyncstatusRequest()
		{
			this.RequestName = "pg_getfullresyncstatus";
			this.pg_getfullresyncstatusrequest = default(string);
		}
	}
	
	[System.Runtime.Serialization.DataContractAttribute(Namespace="http://schemas.microsoft.com/xrm/2011/new/")]
	[Microsoft.Xrm.Sdk.Client.ResponseProxyAttribute("pg_getfullresyncstatus")]
	public partial class pg_getfullresyncstatusResponse : Microsoft.Xrm.Sdk.OrganizationResponse
	{
		
		public static class Fields
		{
			public const string pg_getfullresyncstatusresponse = "pg_getfullresyncstatusresponse";
		}
		
		public const string ActionLogicalName = "pg_getfullresyncstatus";
		
		public pg_getfullresyncstatusResponse()
		{
		}
		
		public string pg_getfullresyncstatusresponse
		{
			get
			{
				if (this.Results.Contains("pg_getfullresyncstatusresponse"))
				{
					return ((string)(this.Results["pg_getfullresyncstatusresponse"]));
				}
				else
				{
					return default(string);
				}
			}
			set
			{
				this.Results["pg_getfullresyncstatusresponse"] = value;
			}
		}
	}
}
#pragma warning restore CS1591
