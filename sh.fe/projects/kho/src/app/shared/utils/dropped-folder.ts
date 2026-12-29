// File trong thư mục kéo thả; relativePath gồm cả tên thư mục gốc, cùng dạng webkitRelativePath của ô chọn thư mục
export interface IFolderFile {
    file: File;
    relativePath: string;
}

// Đọc mọi file của thư mục kéo thả, gồm thư mục con. File lấy qua FileSystemEntry có webkitRelativePath rỗng nên đường dẫn lấy từ fullPath
export async function readDroppedFolder(folder: FileSystemDirectoryEntry): Promise<IFolderFile[]> {
    const files: IFolderFile[] = [];
    const pendingFolders: FileSystemDirectoryEntry[] = [folder];
    while (pendingFolders.length) {
        const reader = pendingFolders.pop()!.createReader();
        // readEntries trả từng đợt (Chrome tối đa 100 mục), gọi tới khi nhận đợt rỗng
        for (let entries = await readEntries(reader); entries.length; entries = await readEntries(reader)) {
            const fileEntries = entries.filter((entry): entry is FileSystemFileEntry => entry.isFile);
            pendingFolders.push(...entries.filter((entry): entry is FileSystemDirectoryEntry => entry.isDirectory));
            files.push(
                ...(await Promise.all(
                    fileEntries.map(async (entry) => ({ file: await readFile(entry), relativePath: entry.fullPath.replace(/^\//, '') })),
                )),
            );
        }
    }
    return files;
}

// Mọi file được kéo thả, thư mục thì lấy cả file bên trong. Đọc items trước lần await đầu vì sau đó DataTransfer hết hiệu lực
export async function readDroppedFiles(event: DragEvent): Promise<File[]> {
    const files: File[] = [];
    const folders: FileSystemDirectoryEntry[] = [];
    for (const item of Array.from(event.dataTransfer?.items ?? [])) {
        const entry = item.webkitGetAsEntry();
        const file = item.getAsFile();
        if (entry?.isDirectory) folders.push(entry as FileSystemDirectoryEntry);
        else if (file) files.push(file);
    }
    for (const folder of folders) {
        files.push(...(await readDroppedFolder(folder)).map((item) => item.file));
    }
    return files;
}

function readEntries(reader: FileSystemDirectoryReader) {
    return new Promise<FileSystemEntry[]>((resolve, reject) => reader.readEntries(resolve, reject));
}

function readFile(entry: FileSystemFileEntry) {
    return new Promise<File>((resolve, reject) => entry.file(resolve, reject));
}
