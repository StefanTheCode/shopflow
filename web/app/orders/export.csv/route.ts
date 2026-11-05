import { getOrdersCsv } from "@/lib/api";

// GET /orders/export.csv - the browser downloads the CSV from the web app, which gets it from the API
// via lib/api.ts. The API URL stays on the server.
export async function GET() {
    const csv = await getOrdersCsv();

    return new Response(csv, {
        headers: {
            "Content-Type": "text/csv; charset=utf-8",
            "Content-Disposition": 'attachment; filename="orders.csv"',
        },
    });
}
