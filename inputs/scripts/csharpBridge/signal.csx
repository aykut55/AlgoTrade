// Signal asamasi - globals: Data (List<StockData>), Indicators (IndicatorManager)
//
// gurultuAzaltma.md analizinin (bkz. SimpleComboStrategyRule004.cs, ruleModeIndex=5/"v6")
// Bridge Panel'e tasinmis hali - temel kosul Bollinger bant kirilimi (crossover, "koşul
// sürdükçe her bar" DEGIL - v1 denemesinde bu yuzden komisyon kar'in 12 katina cikmisti),
// onay filtresi LY/HY aralik ucundan uzaklik (analizdeki en yuksek lift'li, yeterli
// orneklemli bulgu - bkz. gurultuAzaltma.md §7).
//
// return: object[] { signals, indicatorNames, indicatorValues }
//   signals        : TradeSignals[] (Data.Count uzunlugunda)
//   indicatorNames : string[] (OHLC panelinde cizilecek indikator adlari)
//   indicatorValues: object[] (indicatorNames ile ayni sirada double[] dizileri)
//
// Pozisyon ve ek filtre mantigi burada degildir; bkz. filter.csx.

const int bollingerPeriod = 20;
const double bollingerMultiplier = 2.0;
const int hyLyPeriod = 20;
const int macdFastPeriod = 12;
const int macdSlowPeriod = 26;
const int macdSignalPeriod = 9;

var close = Indicators.Trend.ResolvePriceSource(PriceSource.Close);

var bollinger = Indicators.Volatility.BollingerBands(close, bollingerPeriod, bollingerMultiplier);
var upper = bollinger.Upper;
var lower = bollinger.Lower;

var hhv = Indicators.Utils.HHV(Indicators.GetHighPrices(), hyLyPeriod);
var llv = Indicators.Utils.LLV(Indicators.GetLowPrices(), hyLyPeriod);
var hy = Indicators.Utils.HY(close, hhv);
var ly = Indicators.Utils.LY(close, llv);

// Sadece plot/gozlem icin - sinyal mantiginda KULLANILMIYOR (v8 denemesinde MACD'nin
// LY/HY'ye cok korelasyonlu oldugu, ek secicilik getirmedigi gorulmustu).
var macdHistogram = Indicators.Momentum.MACD(close, macdFastPeriod, macdSlowPeriod, macdSignalPeriod).Histogram;

if (upper.Length != close.Length || lower.Length != close.Length || hy.Length != close.Length || ly.Length != close.Length)
    throw new InvalidOperationException("Indikator seri uzunlugu veriyle uyusmuyor.");

var signals = new TradeSignals[close.Length];

int warmup = Math.Max(bollingerPeriod, Math.Max(hyLyPeriod, macdSlowPeriod + macdSignalPeriod));
for (int i = warmup; i < close.Length; i++)
{
    // Kesisim (crossover): SADECE bandin disina ILK gectigi barda sinyal.
    bool crossesAboveUpper = close[i - 1] <= upper[i - 1] && close[i] > upper[i];
    bool crossesBelowLower = close[i - 1] >= lower[i - 1] && close[i] < lower[i];

    bool buy  = crossesAboveUpper && ly[i] > 1.0;   // dipten uzak - lift ~9.46
    bool sell = crossesBelowLower && hy[i] < -1.0;  // zirveden uzak - lift ~7.54

    if (buy)
        signals[i] = TradeSignals.Buy;
    else if (sell)
        signals[i] = TradeSignals.Sell;
}

var indicatorNames = new[] { "BollingerUpper", "BollingerLower", "HY", "LY", "MACDHistogram" };
var indicatorValues = new object[] { upper, lower, hy, ly, macdHistogram };

return new object[] { signals, indicatorNames, indicatorValues };
