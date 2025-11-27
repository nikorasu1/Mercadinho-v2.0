using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using MySqlConnector;

namespace Mercadinho
{
    internal class ServicosDAL
    {
        const string strCon = "server=127.0.0.1;userid=root;password=Mysql2@;database=teste";
        const string arqNumCupom = @"C:\TEMP\NUMCUPOM.TXT";

        public static List<String> ObterTabelaProdutos() 
        {
            MySqlConnection conn;
            conn = new MySqlConnection(strCon);

            try
            {
                conn.Open();
                Console.WriteLine("Conectado ao banco!");
            }
            catch
            {
                Console.WriteLine("Falha na conexão!");
            }

            List<String> listaTemp = new List<string>();

            MySqlCommand cmd = new MySqlCommand();
            cmd.CommandText = "SELECT * FROM Produtos;";
            cmd.Connection = conn;
            MySqlDataReader reader = cmd.ExecuteReader();
            

            while (reader.Read())
            {
                string linhaCompleta = "";

                for (int i = 0; i < reader.FieldCount; i++)
                {
                    linhaCompleta += reader[i].ToString();

                    if (i != reader.FieldCount - 1)
                        linhaCompleta += ",";
                }

                listaTemp.Add(linhaCompleta);
            }
            reader.Close();
            conn.Close();

            return listaTemp;
        }
        public static int ObterProxNumCupom()
        {
            try
            {   

                MySqlConnection conn = new MySqlConnection(strCon);
                string query = "SELECT EXISTS(SELECT 1 FROM cupom)";
                conn.Open();
                MySqlCommand cmd = new MySqlCommand(query, conn);

                bool temDados = Convert.ToBoolean(cmd.ExecuteScalar());

                if (temDados)
                {
                    query = "SELECT COUNT(*) FROM cupom";
                    cmd = new MySqlCommand(query, conn);
                    int num = Convert.ToInt32(cmd.ExecuteScalar());
                    conn.Close();
                    return num + 1;                 
                }             
            }
            catch (Exception ex)
            {
                Console.WriteLine("Erro ao obter número do cupom: " + ex.Message + "(RETORNANDO 1 COMO PADRÃO)");
            }
            return 1;
        }

        public static void AtualizarProxNumCupom(int proximoNumCupom)
        {           
            try 
            {
                using FileStream fs = new FileStream(arqNumCupom, FileMode.OpenOrCreate, FileAccess.Write);
                using StreamWriter sw = new StreamWriter(fs);

                int novoNumCupom = proximoNumCupom + 1;
                sw.Write(novoNumCupom);
            }
            catch (Exception ex) 
            {
                Console.WriteLine("Erro ao atualizar:"+ ex.Message);
            }
              
        }
        public static bool GravarCupom(Cupom cupom) 
        {
            try 
            {
                MySqlConnection conn = new MySqlConnection(strCon);
                conn.Open();
                string query;
                string nomeArquivo = @"C:\TEMP\CUPOM" + cupom.numeroCupom.ToString().PadLeft(6, '0') + ".CSV";

                using FileStream fs = new FileStream(nomeArquivo, FileMode.Create, FileAccess.Write);
                using StreamWriter sw = new StreamWriter(fs);

                query = "INSERT INTO cupom VALUES (@num_cupom, @data_emissao, @cpf_cliente)";

                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@num_cupom", cupom.numeroCupom);
                    cmd.Parameters.AddWithValue("@data_emissao", cupom.DataEmissaoCupom);
                    cmd.Parameters.AddWithValue("@cpf_cliente", cupom.CpfCliente);
                    cmd.ExecuteNonQuery();
                }
     
                sw.WriteLine("NÚMERO CUPOM: {0}, DATA: {1}, CPF: {2}", cupom.numeroCupom, cupom.DataEmissaoCupom, cupom.CpfCliente);

                query = "INSERT INTO itens_cupom (num_cupom, codigo_produto, quantidade, preco_unitario) " +
                    "VALUES (@num_cupom, @codigo_produto, @quantidade, @preco_unitario)";

                foreach(ItemCupom item in cupom.GetItemCupoms())
                {
                    sw.WriteLine("Código: {0}, Produto: {1}, Quantidade: {2:0.00}, Preço Unitario: R$ {3:0.00}"
                        , item.Produto.Codigo, item.Produto.Descricao, item.Quantidade, item.Produto.Preco);

                    using (MySqlCommand cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@num_cupom", cupom.numeroCupom);
                        cmd.Parameters.AddWithValue("@codigo_produto", item.Produto.Codigo);
                        cmd.Parameters.AddWithValue("@quantidade", item.Quantidade);
                        cmd.Parameters.AddWithValue("@preco_unitario", item.Produto.Preco);
                        cmd.ExecuteNonQuery();
                    }
                }     
                return true;
            }
            
            catch (Exception ex) 
            {
                Console.WriteLine("Erro ao gravar:" + ex.Message);
                return false;
            }             
        }        
    }
}
