interface DonationCardProps {
  donation: {
    id: string;
    donor_name?: string;
    donorName?: string;
    amount: string | number;
    donation_type?: string;
    donationType?: string;
    comment?: string;
    is_special?: boolean | string; // ← Can be string from Redis
    isSpecial?: boolean | string;
    created_at?: string;
    createdAt?: string;
  };
}

function parseStringBoolean(value: boolean | string | undefined): boolean {
  if (typeof value === "boolean") {
    return value;
  }
  if (typeof value === "string") {
    return value.toLowerCase() === "true"; // ✅ Only "true" string is true
  }
  return false;
}

export default function DonationCard({ donation }: DonationCardProps) {
  const donorName = donation.donor_name || donation.donorName || "Anonymous";
  const amount =
    typeof donation.amount === "string"
      ? parseFloat(donation.amount)
      : donation.amount;
  const donationType =
    donation.donation_type || donation.donationType || "one-time";
  const isSpecial =
    parseStringBoolean(donation.is_special) ||
    parseStringBoolean(donation.isSpecial) ||
    false;
  const createdAt = donation.created_at || donation.createdAt;

  return (
    <div
      className={`p-6 rounded-lg shadow-md ${
        isSpecial
          ? "bg-gradient-to-r from-yellow-50 to-yellow-100 border-2 border-yellow-400"
          : "bg-white"
      }`}
    >
      <div className="flex items-start justify-between">
        <div className="flex-1">
          <div className="flex items-center gap-2">
            <h3 className="text-lg font-semibold text-gray-900">{donorName}</h3>
            {isSpecial && (
              <span className="px-2 py-1 text-xs font-semibold text-yellow-800 bg-yellow-200 rounded-full">
                ⭐ Special
              </span>
            )}
          </div>

          <div className="mt-2 flex items-center gap-4">
            <span className="text-2xl font-bold text-green-600">
              ${amount.toFixed(2)}
            </span>
            <span className="px-3 py-1 text-sm text-gray-600 bg-gray-100 rounded-full">
              {donationType}
            </span>
          </div>

          {donation.comment && (
            <p className="mt-3 text-gray-700 italic">"{donation.comment}"</p>
          )}

          {createdAt && (
            <p className="mt-2 text-sm text-gray-500">
              {new Date(createdAt).toLocaleString()}
            </p>
          )}
        </div>
      </div>
    </div>
  );
}
