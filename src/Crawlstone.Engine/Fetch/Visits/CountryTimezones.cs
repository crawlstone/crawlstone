namespace Crawlstone.Engine.Fetch.Visits;

// The timezone per country, that of the most people where there are several
internal static class CountryTimezones
{
    // Kiev, not Kyiv: older data of Chrome and of .NET know that name alone
    private const string Zones =
        """
        Africa AO=Luanda BF=Ouagadougou BI=Bujumbura BJ=Porto-Novo BW=Gaborone CD=Kinshasa CF=Bangui
        Africa CG=Brazzaville CI=Abidjan CM=Douala DJ=Djibouti DZ=Algiers EG=Cairo EH=El_Aaiun ER=Asmara
        Africa ET=Addis_Ababa GA=Libreville GH=Accra GM=Banjul GN=Conakry GQ=Malabo GW=Bissau KE=Nairobi
        Africa LR=Monrovia LS=Maseru LY=Tripoli MA=Casablanca ML=Bamako MR=Nouakchott MW=Blantyre MZ=Maputo
        Africa NA=Windhoek NE=Niamey NG=Lagos RW=Kigali SD=Khartoum SL=Freetown SN=Dakar SO=Mogadishu
        Africa SS=Juba ST=Sao_Tome SZ=Mbabane TD=Ndjamena TG=Lome TN=Tunis TZ=Dar_es_Salaam UG=Kampala
        Africa ZA=Johannesburg ZM=Lusaka ZW=Harare
        America AG=Antigua AI=Anguilla AR=Argentina/Buenos_Aires AW=Aruba BB=Barbados BL=St_Barthelemy
        America BO=La_Paz BQ=Kralendijk BR=Sao_Paulo BS=Nassau BZ=Belize CA=Toronto CL=Santiago CO=Bogota
        America CR=Costa_Rica CU=Havana CW=Curacao DM=Dominica DO=Santo_Domingo EC=Guayaquil GD=Grenada
        America GF=Cayenne GL=Nuuk GP=Guadeloupe GT=Guatemala GY=Guyana HN=Tegucigalpa HT=Port-au-Prince
        America JM=Jamaica KN=St_Kitts KY=Cayman LC=St_Lucia MF=Marigot MQ=Martinique MS=Montserrat
        America MX=Mexico_City NI=Managua PA=Panama PE=Lima PM=Miquelon PR=Puerto_Rico PY=Asuncion
        America SR=Paramaribo SV=El_Salvador SX=Lower_Princes TC=Grand_Turk TT=Port_of_Spain US=New_York
        America UY=Montevideo VC=St_Vincent VE=Caracas VG=Tortola VI=St_Thomas
        Antarctica AQ=McMurdo
        Arctic SJ=Longyearbyen
        Asia AE=Dubai AF=Kabul AM=Yerevan AZ=Baku BD=Dhaka BH=Bahrain BN=Brunei BT=Thimphu CN=Shanghai
        Asia CY=Nicosia GE=Tbilisi HK=Hong_Kong ID=Jakarta IL=Jerusalem IN=Kolkata IQ=Baghdad IR=Tehran
        Asia JO=Amman JP=Tokyo KG=Bishkek KH=Phnom_Penh KP=Pyongyang KR=Seoul KW=Kuwait KZ=Almaty
        Asia LA=Vientiane LB=Beirut LK=Colombo MM=Yangon MN=Ulaanbaatar MO=Macau MY=Kuala_Lumpur
        Asia NP=Kathmandu OM=Muscat PH=Manila PK=Karachi PS=Gaza QA=Qatar SA=Riyadh SG=Singapore SY=Damascus
        Asia TH=Bangkok TJ=Dushanbe TL=Dili TM=Ashgabat TW=Taipei UZ=Tashkent VN=Ho_Chi_Minh YE=Aden
        Atlantic BM=Bermuda CV=Cape_Verde FK=Stanley FO=Faroe GS=South_Georgia IS=Reykjavik SH=St_Helena
        Australia AU=Sydney
        Europe AD=Andorra AL=Tirane AT=Vienna AX=Mariehamn BA=Sarajevo BE=Brussels BG=Sofia BY=Minsk
        Europe CH=Zurich CZ=Prague DE=Berlin DK=Copenhagen EE=Tallinn ES=Madrid FI=Helsinki FR=Paris
        Europe GB=London GG=Guernsey GI=Gibraltar GR=Athens HR=Zagreb HU=Budapest IE=Dublin IM=Isle_of_Man
        Europe IT=Rome JE=Jersey LI=Vaduz LT=Vilnius LU=Luxembourg LV=Riga MC=Monaco MD=Chisinau
        Europe ME=Podgorica MK=Skopje MT=Malta NL=Amsterdam NO=Oslo PL=Warsaw PT=Lisbon RO=Bucharest
        Europe RS=Belgrade RU=Moscow SE=Stockholm SI=Ljubljana SK=Bratislava SM=San_Marino TR=Istanbul
        Europe UA=Kiev VA=Vatican XK=Belgrade
        Indian CC=Cocos CX=Christmas IO=Chagos KM=Comoro MG=Antananarivo MU=Mauritius MV=Maldives RE=Reunion
        Indian SC=Mahe TF=Kerguelen YT=Mayotte
        Pacific AS=Pago_Pago CK=Rarotonga FJ=Fiji FM=Pohnpei GU=Guam KI=Tarawa MH=Majuro MP=Saipan NC=Noumea
        Pacific NF=Norfolk NR=Nauru NU=Niue NZ=Auckland PF=Tahiti PG=Port_Moresby PN=Pitcairn PW=Palau
        Pacific SB=Guadalcanal TK=Fakaofo TO=Tongatapu TV=Funafuti UM=Wake VU=Efate WF=Wallis WS=Apia
        """;

    private static readonly Dictionary<string, string> ByCountry = Zones
        .Split('\n', StringSplitOptions.TrimEntries)
        .Select(line => line.Split(' '))
        .SelectMany(words => words.Skip(1), (words, zone) => (Area: words[0], Zone: zone.Split('=')))
        .ToDictionary(
            entry => entry.Zone[0], entry => $"{entry.Area}/{entry.Zone[1]}", StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyCollection<string> All => ByCountry.Values;

    // Null for a country Crawlstone knows no timezone of
    public static string? Of(string? country) => country is null ? null : ByCountry.GetValueOrDefault(country);
}
