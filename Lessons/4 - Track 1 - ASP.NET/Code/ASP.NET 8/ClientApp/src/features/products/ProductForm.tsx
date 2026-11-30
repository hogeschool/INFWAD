import { useState } from "react";
import type { SubmitEvent } from "react";
import type { Product } from "../../types/Product";
import type { ProductData } from "../../api/products";
import * as categoriesApi from "../../api/categories";
import { useFetch } from "../../hooks/useFetch";
import styles from "./Products.module.css";

type ProductFormProps = {
  editingProduct: Product | null;
  onAdd: (data: ProductData) => Promise<boolean>;
  onUpdate: (id: number, data: ProductData) => Promise<boolean>;
  onCancel: () => void;
};

export function ProductForm({
  editingProduct,
  onAdd,
  onUpdate,
  onCancel,
}: ProductFormProps) {
  const [name, setName] = useState(editingProduct?.name ?? "");
  const [price, setPrice] = useState(editingProduct?.price ?? 0);
  const [categoryId, setCategoryId] = useState(
    editingProduct?.category.id ?? 0,
  );
  const [formError, setFormError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const { data: categories, error: categoriesError } = useFetch(
    categoriesApi.getAll,
    [],
  );

  async function handleSubmit(event: SubmitEvent) {
    event.preventDefault();
    if (name.trim() === "" || price <= 0 || categoryId === 0) {
      setFormError(
        "A product needs a name, a price above zero, and a category.",
      );
      return;
    }
    setFormError(null);

    const data: ProductData = {
      name,
      price,
      categoryId,
      tagIds: editingProduct?.tags.map((tag) => tag.id) ?? [],
    };

    setSaving(true);
    const saved = editingProduct
      ? await onUpdate(editingProduct.id, data)
      : await onAdd(data);
    setSaving(false);

    if (saved) {
      setName("");
      setPrice(0);
      setCategoryId(0);
    }
  }

  return (
    <div className={styles["product-form"]}>
      <form onSubmit={handleSubmit}>
        <h2>{editingProduct ? "Edit product" : "Add product"}</h2>
        <input
          type="text"
          value={name}
          onChange={(event) => setName(event.target.value)}
        />
        <input
          type="number"
          value={price}
          onChange={(event) => setPrice(Number(event.target.value))}
        />
        <select
          value={categoryId}
          onChange={(event) => setCategoryId(Number(event.target.value))}
        >
          <option value={0}>Choose a category</option>
          {(categories ?? []).map((category) => (
            <option key={category.id} value={category.id}>
              {category.name}
            </option>
          ))}
        </select>
        {categoriesError && <p>Could not load the categories.</p>}
        <button type="submit" disabled={saving}>
          {saving ? "Saving..." : editingProduct ? "Save" : "Add"}
        </button>
        {editingProduct && (
          <button type="button" onClick={onCancel}>
            Cancel
          </button>
        )}
        {formError && <p>{formError}</p>}
      </form>
    </div>
  );
}
