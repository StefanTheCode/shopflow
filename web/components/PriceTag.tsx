import { discountLabel, formatPrice } from "@/lib/format";

type PriceTagProps = {
    price: number;
    discountedPrice: number | null;
    className?: string;
};

// Regular price, or - during a promotion - old price struck through, new price and a "-20%" badge.
export function PriceTag({ price, discountedPrice, className = "" }: PriceTagProps) {
    if (discountedPrice === null) {
        return <span className={`font-bold ${className}`}>{formatPrice(price)}</span>;
    }

    return (
        <span className={`flex flex-wrap items-baseline gap-2 ${className}`}>
            <s className="text-base font-medium text-slate-400">
                <span className="sr-only">Was </span>
                {formatPrice(price)}
            </s>
            <span className="font-bold text-rose-600">{formatPrice(discountedPrice)}</span>
            <span className="self-center rounded-full bg-rose-100 px-2 py-0.5 text-xs font-semibold text-rose-700">
                {discountLabel(price, discountedPrice)}
            </span>
        </span>
    );
}
