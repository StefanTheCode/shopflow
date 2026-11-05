import { Suspense } from "react";
import { getProducts } from "@/lib/api";
import { formatPrice } from "@/lib/format";

// TODO: make this look like the rest of the app
async function ProductsTable() {
    const { items } = await getProducts();
    return (
        <table border={1}>
            <thead>
                <tr>
                    <th>Id</th>
                    <th>Name</th>
                    <th>Category</th>
                    <th>Price</th>
                    <th>Stock</th>
                </tr>
            </thead>
            <tbody>
                {items.map((p) => (
                    <tr key={p.id}>
                        <td>{p.id}</td>
                        <td>{p.name}</td>
                        <td>{p.categoryName}</td>
                        <td>{formatPrice(p.price)}</td>
                        <td>{p.stock}</td>
                    </tr>
                ))}
            </tbody>
        </table>
    );
}

export default function AdminPage() {
    return (
        <div>
            <h1>Products admin</h1>
            <Suspense fallback={<p>Loading...</p>}>
                <ProductsTable />
            </Suspense>
        </div>
    );
}
